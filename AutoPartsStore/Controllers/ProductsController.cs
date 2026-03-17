using AutoPartsStore.Data;
using AutoPartsStore.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoPartsStore.Controllers;

public class ProductsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _env;

    public ProductsController(ApplicationDbContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

    // GET: Products — достъпно за всички
    [AllowAnonymous]
    public async Task<IActionResult> Index(string? searchString, string? category)
    {
        // Уникални категории за падащото меню
        ViewBag.Categories = await _context.Products
            .Where(p => p.Category != null && p.Category != "")
            .Select(p => p.Category!)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync();

        ViewBag.CurrentSearch   = searchString;
        ViewBag.CurrentCategory = category;

        var query = _context.Products.AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchString))
            query = query.Where(p => p.Name.Contains(searchString));

        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(p => p.Category == category);

        var products = await query.ToListAsync();
        return View(products);
    }

    // GET: Products/Details/5 — достъпно за всички
    [AllowAnonymous]
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
            return NotFound();

        var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == id);
        if (product == null)
            return NotFound();

        return View(product);
    }

    // GET: Products/Create — само за Admin
    [Authorize(Roles = "Admin")]
    public IActionResult Create()
    {
        return View();
    }

    // POST: Products/Create — само за Admin
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([Bind("Name,Description,Price,StockQuantity,Category,RepairGuide,ImageFile")] Product product)
    {
        if (ModelState.IsValid)
        {
            product.ImageUrl = await SaveImageAsync(product.ImageFile);
            _context.Add(product);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(product);
    }

    // GET: Products/Edit/5 — само за Admin
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
            return NotFound();

        var product = await _context.Products.FindAsync(id);
        if (product == null)
            return NotFound();

        return View(product);
    }

    // POST: Products/Edit/5 — само за Admin
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Description,Price,StockQuantity,Category,RepairGuide,ImageUrl,ImageFile")] Product product)
    {
        if (id != product.Id)
            return NotFound();

        if (ModelState.IsValid)
        {
            // Ако е качен нов файл — запиши го и замени стария път
            if (product.ImageFile != null)
                product.ImageUrl = await SaveImageAsync(product.ImageFile);

            try
            {
                _context.Update(product);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.Products.Any(p => p.Id == product.Id))
                    return NotFound();
                throw;
            }
            return RedirectToAction(nameof(Index));
        }
        return View(product);
    }

    // GET: Products/Delete/5 — само за Admin
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
            return NotFound();

        var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == id);
        if (product == null)
            return NotFound();

        return View(product);
    }

    // POST: Products/Delete/5 — само за Admin
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var product = await _context.Products.FindAsync(id);
        if (product != null)
        {
            try
            {
                _context.Products.Remove(product);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                TempData["ErrorMessage"] = "Тази част не може да бъде изтрита, защото вече присъства в клиентски поръчки. Моля, първо премахнете поръчките или маркирайте частта като неактивна.";
                return RedirectToAction(nameof(Index));
            }
        }
        return RedirectToAction(nameof(Index));
    }

    // Помощен метод: запазва файла и връща относителния път
    private async Task<string?> SaveImageAsync(IFormFile? file)
    {
        if (file == null || file.Length == 0)
            return null;

        var uploadsDir = Path.Combine(_env.WebRootPath, "images", "products");
        Directory.CreateDirectory(uploadsDir);

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName   = $"{Guid.NewGuid()}{extension}";
        var filePath   = Path.Combine(uploadsDir, fileName);

        using var stream = new FileStream(filePath, FileMode.Create);
        await file.CopyToAsync(stream);

        return $"images/products/{fileName}";
    }
}
