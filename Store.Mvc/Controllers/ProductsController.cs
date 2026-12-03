using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using Store.Mvc.Mapping;
using Store.Mvc.Models;
using Store.Mvc.Security;
using Store.Mvc.Sorting;
using StoreBL.Categories;
using StoreBL.Exceptions;
using StoreBL.Products;
using StoreDTO;

namespace Store.Mvc.Controllers;

[Authorize(Roles = AppRoles.ProductManager)]
public class ProductsController(
    IProductService productService,
    ICategoryService categoryService,
    IMapper mapper,
    ILogger<ProductsController> logger,
    IStringLocalizer<ProductsController> localizer) : Controller
{
    public async Task<IActionResult> Index(string? search, int? categoryId, string? sort, CancellationToken cancellationToken)
    {
        var products = await productService.SearchAsync(search, categoryId, cancellationToken);
        logger.LogDebug("Search {Search} in category {CategoryId} found {Count} products", search, categoryId, products.Count);

        var categories = await categoryService.GetAllAsync(cancellationToken);
        var categoryNames = categories.ToDictionary(c => c.CategoryId, c => c.CategoryName);

        var items = mapper.Map<List<ProductDisplayViewModel>>(products,
            opts => opts.Items[DtoToViewModelProfile.CategoryNamesKey] = categoryNames);

        var model = new ProductIndexViewModel
        {
            Sort = sort,
            Search = search,
            CategoryId = categoryId,
            Categories = new SelectList(categories, nameof(CategoryDTO.CategoryId), nameof(CategoryDTO.CategoryName), categoryId),
            Products = SortProducts(items, sort)
        };
        return View(model);
    }

    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var model = await GetDisplayModelAsync(id, cancellationToken);
        if (model == null)
        {
            return NotFound();
        }

        return View(model);
    }

    public async Task<IActionResult> Create(int? categoryId, CancellationToken cancellationToken)
    {
        var model = new ProductEditViewModel { CategoryId = categoryId };
        await FillCategoriesAsync(model, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductEditViewModel model, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var product = await productService.CreateAsync(model.ToDto(), cancellationToken);
                logger.LogInformation("Product {ProductId} {ProductName} created by {User}",
                    product.ProductId, model.ProductName.Trim(), User.Identity?.Name);
                TempData["StatusMessage"] = localizer["Товар «{0}» створено.", model.ProductName.Trim()].Value;
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessRuleException ex)
            {
                AddErrors(ex);
            }
        }

        await FillCategoriesAsync(model, cancellationToken);
        return View(model);
    }

    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var product = await productService.GetByIdAsync(id, cancellationToken);
        if (product == null)
        {
            return NotFound();
        }

        var model = ProductEditViewModel.FromDto(product);
        await FillCategoriesAsync(model, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProductEditViewModel model, CancellationToken cancellationToken)
    {
          using var scope = logger.BeginScope("Editing product {ProductId}", id);

        var product = await productService.GetByIdAsync(id, cancellationToken);
        if (product == null)
        {
            return NotFound();
        }

        model.ProductId = id;
        if (ModelState.IsValid)
        {
            try
            {
                model.ApplyTo(product);
                if (!await productService.UpdateAsync(product, cancellationToken))
                {
                    return NotFound();
                }

                logger.LogInformation("Product {ProductName} updated by {User}", model.ProductName.Trim(), User.Identity?.Name);
                TempData["StatusMessage"] = localizer["Товар «{0}» збережено.", model.ProductName.Trim()].Value;
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessRuleException ex)
            {
                AddErrors(ex);
            }
        }

        await FillCategoriesAsync(model, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Block(int id, CancellationToken cancellationToken)
    {
        var model = await GetDisplayModelAsync(id, cancellationToken);
        if (model == null)
        {
            return NotFound();
        }

        try
        {
            await productService.BlockAsync(id, cancellationToken);
            logger.LogInformation("Product {ProductId} {ProductName} blocked by {User}", id, model.ProductName, User.Identity?.Name);
            TempData["StatusMessage"] = localizer["Товар «{0}» заблоковано.", model.ProductName].Value;
        }
        catch (BusinessRuleException ex)
        {
            logger.LogInformation("Business rule violated: {Errors}", ex.Errors);
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Unblock(int id, CancellationToken cancellationToken)
    {
        var model = await GetDisplayModelAsync(id, cancellationToken);
        if (model == null)
        {
            return NotFound();
        }

        try
        {
            await productService.UnblockAsync(id, cancellationToken);
            logger.LogInformation("Product {ProductId} {ProductName} unblocked by {User}", id, model.ProductName, User.Identity?.Name);
            TempData["StatusMessage"] = localizer["Товар «{0}» розблоковано.", model.ProductName].Value;
        }
        catch (BusinessRuleException ex)
        {
            logger.LogInformation("Business rule violated: {Errors}", ex.Errors);
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var model = await GetDisplayModelAsync(id, cancellationToken);
        if (model == null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        var model = await GetDisplayModelAsync(id, cancellationToken);
        if (model == null)
        {
            return NotFound();
        }

        try
        {
            await productService.DeleteAsync(id, cancellationToken);
            logger.LogInformation("Product {ProductId} {ProductName} deleted by {User}", id, model.ProductName, User.Identity?.Name);
            TempData["StatusMessage"] = localizer["Товар «{0}» видалено.", model.ProductName].Value;
            return RedirectToAction(nameof(Index));
        }
        catch (BusinessRuleException ex)
        {
            AddErrors(ex);
            return View(model);
        }
    }

    public async Task<IActionResult> History(int id, CancellationToken cancellationToken)
    {
        var product = await productService.GetByIdAsync(id, cancellationToken);
        if (product == null)
        {
            return NotFound();
        }

        var history = await productService.GetPriceHistoryAsync(id, cancellationToken);
        return View(new PriceHistoryViewModel
        {
            ProductId = id,
            ProductName = product.ProductName,
            History = mapper.Map<List<PriceHistoryItemViewModel>>(history)
        });
    }

    [AcceptVerbs("GET", "POST")]
    public async Task<IActionResult> CheckDuplicate(string? productName, int? categoryId, int productId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(productName) || categoryId == null)
        {
            return Json(true);
        }

        var product = new ProductDTO { ProductId = productId, ProductName = productName, CategoryId = categoryId.Value };
        if (await productService.IsDuplicateAsync(product, cancellationToken))
        {
            return Json(localizer["Товар «{0}» вже є в цій категорії.", productName.Trim()].Value);
        }

        return Json(true);
    }

    private static List<ProductDisplayViewModel> SortProducts(List<ProductDisplayViewModel> products, string? sort)
    {
        return (sort switch
        {
            "id" => products.OrderBy(p => p.ProductId),
            "id_desc" => products.OrderByDescending(p => p.ProductId),
            "name" => products.OrderBy(p => p.ProductName, NameComparer.Ukrainian),
            "name_desc" => products.OrderByDescending(p => p.ProductName, NameComparer.Ukrainian),
            "category" => products.OrderBy(p => p.CategoryName, StringComparer.CurrentCultureIgnoreCase),
            "category_desc" => products.OrderByDescending(p => p.CategoryName, StringComparer.CurrentCultureIgnoreCase),
            "purchase" => products.OrderBy(p => p.PurchasePrice),
            "purchase_desc" => products.OrderByDescending(p => p.PurchasePrice),
            "selling" => products.OrderBy(p => p.SellingPrice),
            "selling_desc" => products.OrderByDescending(p => p.SellingPrice),
            "status" => products.OrderBy(p => p.IsBlocked),
            "status_desc" => products.OrderByDescending(p => p.IsBlocked),
            "updated" => products.OrderBy(p => p.RowUpdateTime),
            "updated_desc" => products.OrderByDescending(p => p.RowUpdateTime),
            _ => products.AsEnumerable()
        }).ToList();
    }
    private async Task FillCategoriesAsync(ProductEditViewModel model, CancellationToken cancellationToken)
    {
        var categories = await categoryService.GetAllAsync(cancellationToken);
        model.Categories = new SelectList(categories.Where(c => !c.IsDeleted),
            nameof(CategoryDTO.CategoryId), nameof(CategoryDTO.CategoryName), model.CategoryId);
    }

    private void AddErrors(BusinessRuleException ex)
    {
        logger.LogInformation("Business rule violated: {Errors}", ex.Errors);
        foreach (var error in ex.Errors)
        {
            ModelState.AddModelError(string.Empty, error);
        }
    }

    private async Task<ProductDisplayViewModel?> GetDisplayModelAsync(int id, CancellationToken cancellationToken)
    {
        var product = await productService.GetByIdAsync(id, cancellationToken);
        if (product == null)
        {
            return null;
        }

        var categoryNames = await GetCategoryNamesAsync(cancellationToken);
        return mapper.Map<ProductDisplayViewModel>(product,
            opts => opts.Items[DtoToViewModelProfile.CategoryNamesKey] = categoryNames);
    }

    private async Task<Dictionary<int, string>> GetCategoryNamesAsync(CancellationToken cancellationToken)
    {
        var categories = await categoryService.GetAllAsync(cancellationToken);
        return categories.ToDictionary(c => c.CategoryId, c => c.CategoryName);
    }
}
