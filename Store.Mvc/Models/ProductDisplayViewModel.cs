namespace Store.Mvc.Models;

public class ProductDisplayViewModel
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal PurchasePrice { get; set; }
    public decimal SellingPrice { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public bool IsBlocked { get; set; }
    public DateTime? RowUpdateTime { get; set; }
}
