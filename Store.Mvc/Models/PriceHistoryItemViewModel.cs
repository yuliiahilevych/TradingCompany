namespace Store.Mvc.Models;

public class PriceHistoryItemViewModel
{
    public DateTime RowInsertTime { get; set; }
    public decimal OldPurchasePrice { get; set; }
    public decimal NewPurchasePrice { get; set; }
    public decimal OldSellingPrice { get; set; }
    public decimal NewSellingPrice { get; set; }
}
