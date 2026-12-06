using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.CloudWatchDashboard.Api;

[ApiController]
[Route("CloudWatchDashboard")]
[Authorize(Policy = "RequiresElevation")] // admins only
public class CloudWatchDashboardController : ControllerBase
{
    private readonly ILogger<CloudWatchDashboardController> _logger;

    public CloudWatchDashboardController(ILogger<CloudWatchDashboardController> logger)
    {
        _logger = logger;
    }

    /// <summary>Max range: CloudWatch keeps 1-hour data for 455 days, so cap at that.</summary>
    private const int MaxHours = 455 * 24;

    /// <summary>Runs the CLI and returns the rendered dashboard HTML.</summary>
    /// <param name="hours">Show the past N hours. Defaults to the configured DefaultHours.</param>
    [HttpGet("Html")]
    [Produces("text/html")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> GetHtml([FromQuery] int? hours, CancellationToken cancellationToken)
    {
        var config = Plugin.Instance?.Configuration
            ?? throw new InvalidOperationException("Plugin not initialized.");

        hours ??= config.DefaultHours > 0 ? config.DefaultHours : null;
        if (hours is < 1 or > MaxHours)
        {
            return BadRequest($"hours must be between 1 and {MaxHours}.");
        }

        try
        {
            var html = await CliRunner.RenderAsync(config, hours, cancellationToken).ConfigureAwait(false);
            return Content(html, "text/html; charset=utf-8");
        }
        catch (Exception ex) when (ex is InvalidOperationException or TimeoutException)
        {
            _logger.LogError(ex, "Failed to render CloudWatch dashboard");
            return StatusCode(StatusCodes.Status502BadGateway, ex.Message);
        }
    }
}
