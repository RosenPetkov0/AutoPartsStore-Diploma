namespace AutoPartsStore.Models.ViewModels;

public class DashboardViewModel
{
    public decimal TotalRevenue        { get; set; }
    public decimal CompletedRevenue    { get; set; }
    public int     TotalOrdersCount    { get; set; }
    public int     PendingOrdersCount  { get; set; }
    public int     TotalProductsCount  { get; set; }
    public List<Product> LowStockProducts { get; set; } = [];
}
