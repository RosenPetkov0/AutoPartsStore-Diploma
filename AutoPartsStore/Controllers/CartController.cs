using AutoPartsStore.Data;
using AutoPartsStore.Models;
using AutoPartsStore.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoPartsStore.Controllers;

public class CartController : Controller
{
    private const string CartKey = "Cart";

    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public CartController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: Cart
    public IActionResult Index()
    {
        var cart = GetCart();
        return View(cart);
    }

    // GET: Cart/AddToCart/5
    public async Task<IActionResult> AddToCart(int id)
    {
        var product = await _context.Products.FindAsync(id);
        if (product == null || product.StockQuantity <= 0)
            return RedirectToAction("Index", "Products");

        var cart = GetCart();
        var item = cart.FirstOrDefault(i => i.ProductId == id);

        if (item != null)
        {
            // Не позволяваме количество над наличния запас
            if (item.Quantity < product.StockQuantity)
                item.Quantity++;
        }
        else
        {
            cart.Add(new CartItemViewModel
            {
                ProductId = product.Id,
                ProductName = product.Name,
                Price = product.Price,
                Quantity = 1
            });
        }

        SaveCart(cart);
        return RedirectToAction(nameof(Index));
    }

    // POST: Cart/RemoveFromCart
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult RemoveFromCart(int productId)
    {
        var cart = GetCart();
        cart.RemoveAll(i => i.ProductId == productId);
        SaveCart(cart);
        return RedirectToAction(nameof(Index));
    }

    // POST: Cart/Checkout
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout()
    {
        var cart = GetCart();
        if (cart.Count == 0)
        {
            TempData["Error"] = "Количката е празна.";
            return RedirectToAction(nameof(Index));
        }

        var userId = _userManager.GetUserId(User)!;

        // Зарежди продуктите от базата и провери наличностите
        var productIds = cart.Select(i => i.ProductId).ToList();
        var products = await _context.Products
            .Where(p => productIds.Contains(p.Id))
            .ToListAsync();

        foreach (var cartItem in cart)
        {
            var product = products.First(p => p.Id == cartItem.ProductId);
            if (product.StockQuantity < cartItem.Quantity)
            {
                TempData["Error"] = $"Недостатъчна наличност за \"{product.Name}\". Налични: {product.StockQuantity} бр.";
                return RedirectToAction(nameof(Index));
            }
        }

        // Създай поръчката
        var order = new Order
        {
            UserId = userId,
            OrderDate = DateTime.UtcNow,
            Status = "Очаквана",
            TotalAmount = cart.Sum(i => i.Total),
            OrderItems = cart.Select(i => new OrderItem
            {
                ProductId = i.ProductId,
                Quantity = i.Quantity,
                UnitPrice = i.Price
            }).ToList()
        };

        _context.Orders.Add(order);

        // Намали наличностите
        foreach (var cartItem in cart)
        {
            var product = products.First(p => p.Id == cartItem.ProductId);
            product.StockQuantity -= cartItem.Quantity;
        }

        await _context.SaveChangesAsync();

        // Изчисти количката
        HttpContext.Session.Remove(CartKey);

        TempData["OrderId"] = order.Id;
        TempData["OrderTotal"] = order.TotalAmount.ToString("F2");
        return RedirectToAction(nameof(Success));
    }

    // GET: Cart/Success
    public IActionResult Success()
    {
        return View();
    }

    // --- Помощни методи ---
    private List<CartItemViewModel> GetCart()
    {
        return HttpContext.Session.GetObject<List<CartItemViewModel>>(CartKey)
               ?? new List<CartItemViewModel>();
    }

    private void SaveCart(List<CartItemViewModel> cart)
    {
        HttpContext.Session.SetObject(CartKey, cart);
    }
}
