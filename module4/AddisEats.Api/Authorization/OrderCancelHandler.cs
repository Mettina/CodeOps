using AddisEats.Api.Models;
using AddisEats.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;

namespace AddisEats.Api.Authorization;

public sealed class OrderCancelHandler : AuthorizationHandler<OperationAuthorizationRequirement, Order>
{
    private readonly InMemoryDb _db;

    public OrderCancelHandler(InMemoryDb db) => _db = db;

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OperationAuthorizationRequirement requirement,
        Order order)
    {
        if (requirement.Name != OrderOperations.Cancel.Name)
            return Task.CompletedTask;

        var userId = OrderReadHandler.GetUserId(context.User);
        var allowed = userId is not null
            && ((context.User.IsInRole("Customer") && order.CustomerId == userId)
                || OrderReadHandler.OwnsRestaurant(_db, context.User, order.RestaurantId));

        if (allowed)
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}
