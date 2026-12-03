namespace Store.Mvc.Security;

/// <summary>
/// Назви ролей для твердження ClaimTypes.Role і атрибута [Authorize(Roles = ...)].
/// </summary>
public static class AppRoles
{
    public const string ProductManager = "ProductManager";
    public const string Seller = "Seller";
}
