using System.Globalization;
namespace Store.Mvc.Sorting;
public static class NameComparer
{
    public static readonly StringComparer Ukrainian = StringComparer.Create(new CultureInfo("uk-UA"), true);
}
