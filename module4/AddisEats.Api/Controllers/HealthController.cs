using AddisEats.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Tags("Health")]
[Route("api/v1/health")]
[AllowAnonymous]
public class HealthController : ControllerBase
{
    private readonly IClock _clock;
    private readonly IWebHostEnvironment _environment;

    public HealthController(IClock clock, IWebHostEnvironment environment)
    {
        _clock = clock;
        _environment = environment;
    }

    /// <summary>Checks that the API process is running.</summary>
    [HttpGet]
    [HttpGet("live")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public IActionResult Get()
        => Ok(new
        {
            utcNow = _clock.UtcNow,
            environment = _environment.EnvironmentName
        });

    /// <summary>Checks that the API is ready to serve traffic.</summary>
    [HttpGet("ready")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Ready()
        => Ok(new
        {
            status = "ready",
            utcNow = _clock.UtcNow,
            environment = _environment.EnvironmentName
        });
}