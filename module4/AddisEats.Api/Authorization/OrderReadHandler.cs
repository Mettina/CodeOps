using System.Security.Claims;
using AddisEats.Api.Data;
using AddisEats.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;

namespace AddisEats.Api.Authorization;

public sealed class OrderReadHandler : AuthorizationHandler<OperationAuthorizationRequirement, Order>
{
    private readonly InMemoryDb _db;

    public OrderReadHandler(InMemoryDb db) => _db = db;

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OperationAuthorizationRequirement requirement,
        Order order)
    {
        if (requirement.Name != OrderOperations.Read.Name)
            return Task.CompletedTask;

        var userId = GetUserId(context.User);
        if (userId is null)
            return Task.CompletedTask;

        var allowed = context.User.IsInRole("Customer") && order.CustomerId == userId
            || OwnsRestaurant(_db, context.User, order.RestaurantId)
            || context.User.IsInRole("Courier") && order.CourierUserId == userId;

        if (allowed)
            context.Succeed(requirement);

        return Task.CompletedTask;
    }

    internal static int? GetUserId(ClaimsPrincipal user)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
        return int.TryParse(value, out var userId) ? userId : null;
    }

    internal static bool OwnsRestaurant(InMemoryDb db, ClaimsPrincipal user, int restaurantId)
    {
        var userId = GetUserId(user);
        return user.IsInRole("Restaurant")
            && user.HasClaim("verified", "true")
            && userId is not null
            && db.Restaurants.Any(r => r.Id == restaurantId && r.OwnerUserId == userId);
    }
}
