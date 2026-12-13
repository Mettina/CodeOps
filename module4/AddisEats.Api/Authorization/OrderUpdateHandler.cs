using AddisEats.Api.Models;
using AddisEats.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;

namespace AddisEats.Api.Authorization;

public sealed class OrderUpdateHandler : AuthorizationHandler<OperationAuthorizationRequirement, Order>
{
    private readonly InMemoryDb _db;

    public OrderUpdateHandler(InMemoryDb db) => _db = db;

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OperationAuthorizationRequirement requirement,
        Order order)
    {
        if (requirement.Name != OrderOperations.Update.Name)
            return Task.CompletedTask;

        var userId = OrderReadHandler.GetUserId(context.User);
        var allowed = userId is not null
            && (OrderReadHandler.OwnsRestaurant(_db, context.User, order.RestaurantId)
                || (context.User.IsInRole("Courier") && order.CourierUserId == userId));

        if (allowed)
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}
