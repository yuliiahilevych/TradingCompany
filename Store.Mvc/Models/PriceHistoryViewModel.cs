namespace Store.Mvc.Models;

public class PriceHistoryViewModel
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public List<PriceHistoryItemViewModel> History { get; set; } = [];
}
