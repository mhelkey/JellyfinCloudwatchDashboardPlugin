using System.Diagnostics;
using Jellyfin.Plugin.CloudWatchDashboard.Configuration;

namespace Jellyfin.Plugin.CloudWatchDashboard;

/// <summary>Runs cw-dashboard-to-html-cli and returns the HTML it prints to stdout.</summary>
public static class CliRunner
{
    public static async Task<string> RenderAsync(PluginConfiguration config, int? hours, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(config.CliPath) || !File.Exists(config.CliPath))
        {
            throw new InvalidOperationException($"CLI not found at '{config.CliPath}'.");
        }

        if (string.IsNullOrWhiteSpace(config.DashboardName) || string.IsNullOrWhiteSpace(config.Region))
        {
            throw new InvalidOperationException("Dashboard name and region must be configured.");
        }

        var psi = new ProcessStartInfo(config.CliPath)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        // ArgumentList passes each value as a separate argv entry: no shell, no quoting issues.
        psi.ArgumentList.Add("--name");
        psi.ArgumentList.Add(config.DashboardName);
        psi.ArgumentList.Add("--region");
        psi.ArgumentList.Add(config.Region);

        if (!string.IsNullOrWhiteSpace(config.ProfileName))
        {
            psi.ArgumentList.Add("--profile-name");
            psi.ArgumentList.Add(config.ProfileName);
        }

        if (!string.IsNullOrWhiteSpace(config.CredsPath))
        {
            psi.ArgumentList.Add("--creds-path");
            psi.ArgumentList.Add(config.CredsPath);
        }

        if (hours is not null)
        {
            psi.ArgumentList.Add("--hours");
            psi.ArgumentList.Add(hours.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(Math.Max(5, config.TimeoutSeconds)));

        using var process = Process.Start(psi)
            ?? throw new InvalidOperationException("Failed to start CLI process.");

        // Read both streams concurrently so a full stderr pipe can't deadlock the child.
        var stdoutTask = process.StandardOutput.ReadToEndAsync(timeout.Token);
        var stderrTask = process.StandardError.ReadToEndAsync(timeout.Token);

        try
        {
            await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
            var stdout = await stdoutTask.ConfigureAwait(false);
            var stderr = await stderrTask.ConfigureAwait(false);

            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException(
                    $"CLI exited with code {process.ExitCode}: {Tail(stderr, 4000)}");
            }

            return stdout;
        }
        catch (OperationCanceledException)
        {
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch (InvalidOperationException)
            {
                // Already exited.
            }

            if (cancellationToken.IsCancellationRequested)
            {
                throw;
            }

            throw new TimeoutException($"CLI did not finish within {config.TimeoutSeconds}s.");
        }
    }

    private static string Tail(string s, int max) => s.Length <= max ? s : s[^max..];
}
