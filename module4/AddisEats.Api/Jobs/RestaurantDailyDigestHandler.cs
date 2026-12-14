using System.Net;
using AddisEats.Api.Auth;
using AddisEats.Api.Data;
using AddisEats.Api.Models;
using AddisEats.Api.Notifications;

namespace AddisEats.Api.Jobs;

public sealed class RestaurantDailyDigestHandler
{
    private static readonly TimeSpan AddisOffset = TimeSpan.FromHours(3);
    private readonly InMemoryDb _database;
    private readonly OrderStore _orders;
    private readonly AuthStore _users;
    private readonly NotificationDispatcher _dispatcher;
    private readonly ILogger<RestaurantDailyDigestHandler> _log;

    public RestaurantDailyDigestHandler(
        InMemoryDb database,
        OrderStore orders,
        AuthStore users,
        NotificationDispatcher dispatcher,
        ILogger<RestaurantDailyDigestHandler> log)
    {
        _database = database;
        _orders = orders;
        _users = users;
        _dispatcher = dispatcher;
        _log = log;
    }

    public async Task SendAsync(DateOnly addisDate, CancellationToken ct)
    {
        DateTimeOffset localStart = new(
            addisDate.ToDateTime(TimeOnly.MinValue),
            AddisOffset);
        DateTime startUtc = localStart.UtcDateTime;
        DateTime endUtc = localStart.AddDays(1).UtcDateTime;
        Order[] daysOrders = _orders.Snapshot()
            .Where(order => order.PlacedOnUtc >= startUtc && order.PlacedOnUtc < endUtc)
            .ToArray();

        foreach (var restaurant in _database.Restaurants)
        {
            ct.ThrowIfCancellationRequested();
            if (restaurant.OwnerUserId is not int ownerId
                || _users.FindById(ownerId) is not User owner
                || string.IsNullOrWhiteSpace(owner.Email))
            {
                _log.LogWarning(
                    "Skipping daily digest for restaurant {RestaurantId}: no owner email is configured",
                    restaurant.Id);
                continue;
            }

            Order[] restaurantOrders = daysOrders
                .Where(order => order.RestaurantId == restaurant.Id)
                .ToArray();
            decimal totalEtb = restaurantOrders.Sum(order => order.TotalEtb);
            string text = string.Join(
                Environment.NewLine,
                $"Daily order digest for {restaurant.Name}",
                $"Date (Addis Ababa): {addisDate:yyyy-MM-dd}",
                $"Orders: {restaurantOrders.Length}",
                $"Order total: {NotificationFormatting.FormatEtb(totalEtb)}");
            string html = $"<html><body><pre>{WebUtility.HtmlEncode(text)}</pre></body></html>";

            await _dispatcher.DispatchAsync(
                new Notification(
                    "RestaurantDailyDigest",
                    new Recipient(owner.Id, owner.FullName, owner.Email, owner.MobileNumber),
                    $"Addis Eats daily digest - {addisDate:yyyy-MM-dd}",
                    text,
                    $"restaurant-digest:{restaurant.Id}:{addisDate:yyyy-MM-dd}",
                    html,
                    $"daily-digest:{addisDate:yyyy-MM-dd}",
                    "email"),
                ct);

            _log.LogInformation(
                "Queued daily digest for restaurant {RestaurantId} on {AddisDate} with {OrderCount} orders",
                restaurant.Id,
                addisDate,
                restaurantOrders.Length);
        }
    }
}
