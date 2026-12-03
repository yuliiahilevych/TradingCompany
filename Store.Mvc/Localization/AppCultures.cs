namespace Store.Mvc.Localization;

/// <summary>
/// Мови сайту. Перша — мова за замовчуванням: тексти в коді й представленнях написані нею,
/// а для інших мов є файли ресурсів .resx у папці Resources.
/// </summary>
public static class AppCultures
{
    public const string Ukrainian = "uk-UA";
    public const string English = "en-US";

    public static readonly string[] Supported = [Ukrainian, English];
}
