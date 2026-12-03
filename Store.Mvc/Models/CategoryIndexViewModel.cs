namespace Store.Mvc.Models;

public class CategoryIndexViewModel
{
    public string? Sort { get; set; }
    public List<CategoryDisplayViewModel> Categories { get; set; } = [];

    public string NextSort(string column)
    {
        return Sort == column ? column + "_desc" : column;
    }

    public string SortMark(string column)
    {
        return Sort == column ? "▲" : Sort == column + "_desc" ? "▼" : string.Empty;
    }
}
