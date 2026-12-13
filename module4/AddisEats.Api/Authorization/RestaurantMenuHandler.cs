using AddisEats.Api.Models;
using AddisEats.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;

namespace AddisEats.Api.Authorization;

public sealed class RestaurantMenuHandler : AuthorizationHandler<OperationAuthorizationRequirement, Restaurant>
{
    private readonly InMemoryDb _db;

    public RestaurantMenuHandler(InMemoryDb db) => _db = db;

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OperationAuthorizationRequirement requirement,
        Restaurant restaurant)
    {
        if (requirement.Name == OrderOperations.ManageMenu.Name
            && OrderReadHandler.OwnsRestaurant(_db, context.User, restaurant.Id))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}
