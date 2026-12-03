using Microsoft.AspNetCore.Mvc.Rendering;
using StoreDTO;

namespace Store.Mvc.Models;

public class ProductIndexViewModel
{
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public string? Sort { get; set; }
    public SelectList Categories { get; set; } = new(Array.Empty<CategoryDTO>());
    public List<ProductDisplayViewModel> Products { get; set; } = [];

    public string NextSort(string column)
    {
        return Sort == column ? column + "_desc" : column;
    }

    public string SortMark(string column)
    {
        return Sort == column ? "▲" : Sort == column + "_desc" ? "▼" : string.Empty;
    }
}
