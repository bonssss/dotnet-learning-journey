namespace AddsEats.Api.Constants;

/// <summary>
/// Role names stored in the database and emitted as JWT role claims.
/// </summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string Customer = "Customer";

    public static readonly string[] All = [Admin, Customer];
}
