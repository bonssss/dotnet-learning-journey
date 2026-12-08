using AddsEats.Api.Constants;
using AddsEats.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using System.Security.Claims;

namespace AddsEats.Api.Authorization;

/// <summary>
/// Customers may only act on their own orders. Administrators may act on any order.
/// </summary>
public class OrderOwnerHandler : AuthorizationHandler<OperationAuthorizationRequirement, Order>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OperationAuthorizationRequirement requirement,
        Order order)
    {
        if (context.User.IsInRole(Roles.Admin))
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? context.User.FindFirstValue("sub");

        if (context.User.IsInRole(Roles.Customer) &&
            int.TryParse(userId, out var parsedUserId) &&
            order.CustomerId == parsedUserId)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
