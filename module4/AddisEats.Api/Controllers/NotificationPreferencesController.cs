using AddisEats.Api.Authorization;
using AddisEats.Api.Errors;
using AddisEats.Api.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/notifications/preferences")]
[Tags("Notifications")]
public sealed class NotificationPreferencesController : ApiControllerBase
{
    private static readonly HashSet<string> ConfigurableKinds = new(StringComparer.Ordinal)
    {
        "CourierAssigned"
    };

    private readonly NotificationPreferenceStore _preferences;

    public NotificationPreferencesController(NotificationPreferenceStore preferences)
        => _preferences = preferences;

    /// <summary>Lists this user's configurable notification preferences.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<NotificationPreference>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<IReadOnlyList<NotificationPreference>> Get()
    {
        int? userId = OrderReadHandler.GetUserId(User);
        if (userId is null)
            return Unauthorized();

        IReadOnlyList<NotificationPreference> saved = _preferences.GetAll(userId.Value);
        var result = ConfigurableKinds
            .OrderBy(kind => kind, StringComparer.Ordinal)
            .Select(kind => saved.FirstOrDefault(preference => preference.Kind == kind)
                ?? new NotificationPreference { UserId = userId.Value, Kind = kind })
            .ToArray();
        return Ok(result);
    }

    /// <summary>Updates email and SMS preferences for a non-mandatory notification kind.</summary>
    [HttpPut("{kind}")]
    [ProducesResponseType(typeof(NotificationPreference), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<NotificationPreference> Set(
        string kind,
        [FromBody] SetNotificationPreferenceRequest request)
    {
        int? userId = OrderReadHandler.GetUserId(User);
        if (userId is null)
            return Unauthorized();
        if (!ConfigurableKinds.Contains(kind))
        {
            return Fail(
                StatusCodes.Status400BadRequest,
                ErrorCodes.NotificationPreferenceNotConfigurable,
                "Notification preference is not configurable.",
                "Choose CourierAssigned.");
        }

        return Ok(_preferences.Set(userId.Value, kind, request));
    }
}
