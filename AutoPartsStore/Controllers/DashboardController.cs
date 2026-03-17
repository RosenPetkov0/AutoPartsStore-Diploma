using AutoPartsStore.Data;
using AutoPartsStore.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoPartsStore.Controllers;

[Authorize(Roles = "Admin")]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _context;

    public DashboardController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var vm = new DashboardViewModel
        {
            // Обща приходност от всички поръчки
            TotalRevenue = await _context.Orders
                .SumAsync(o => o.TotalAmount),

            // Приходност само от завършени поръчки
            CompletedRevenue = await _context.Orders
                .Where(o => o.Status == "Завършена")
                .SumAsync(o => o.TotalAmount),

            TotalOrdersCount = await _context.Orders.CountAsync(),

            // Поръчки, чакащи обработка
            PendingOrdersCount = await _context.Orders
                .CountAsync(o => o.Status == "Очаквана"),

            TotalProductsCount = await _context.Products.CountAsync(),

            // Продукти с наличност ≤ 5 бр., сортирани от най-малко към повече
            LowStockProducts = await _context.Products
                .Where(p => p.StockQuantity <= 5)
                .OrderBy(p => p.StockQuantity)
                .ToListAsync()
        };

        return View(vm);
    }
}
