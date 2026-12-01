using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;

namespace AddsEats.Api.Authorization
{
    public static class OrderOperation
    {
        public static readonly OperationAuthorizationRequirement Read =
            new()
            {
                Name = nameof(Read)
            };

        public static readonly OperationAuthorizationRequirement Create =
            new()
            {
                Name = nameof(Create)
            };

        public static readonly OperationAuthorizationRequirement Update =
            new()
            {
                Name = nameof(Update)
            };

        public static readonly OperationAuthorizationRequirement Delete =
            new()
            {
                Name = nameof(Delete)
            };
    }
}