using AddisEats.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;

namespace AddisEats.Api.Authorization;

public sealed class OrderComplaintHandler : AuthorizationHandler<OperationAuthorizationRequirement, Order>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OperationAuthorizationRequirement requirement,
        Order order)
    {
        if (requirement.Name == OrderOperations.CreateComplaint.Name
            && context.User.IsInRole("Customer")
            && OrderReadHandler.GetUserId(context.User) == order.CustomerId)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
