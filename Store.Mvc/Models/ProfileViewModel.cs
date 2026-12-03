namespace Store.Mvc.Models;

public class ProfileViewModel
{
    public string Login { get; set; } = string.Empty;
    public bool IsProductManager { get; set; }
    public bool IsPersistent { get; set; }
    public DateTimeOffset? IssuedUtc { get; set; }
    public DateTimeOffset? ExpiresUtc { get; set; }
    public List<(string Type, string Value)> Claims { get; set; } = [];
}
