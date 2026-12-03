using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Store.Mvc.Models;
using Store.Mvc.Security;
using Store.Mvc.Sorting;
using StoreBL.Categories;
using StoreBL.Exceptions;
using StoreDTO;

namespace Store.Mvc.Controllers;

[Authorize(Roles = AppRoles.ProductManager)]
public class CategoriesController(
    ICategoryService categoryService,
    IMapper mapper,
    ILogger<CategoriesController> logger,
    IStringLocalizer<CategoriesController> localizer) : Controller
{
    public async Task<IActionResult> Index(string? sort, CancellationToken cancellationToken)
    {
        var categories = await categoryService.GetAllAsync(cancellationToken);
        var items = mapper.Map<List<CategoryDisplayViewModel>>(categories);

        var model = new CategoryIndexViewModel
        {
            Sort = sort,
            Categories = SortCategories(items, sort)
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

    public IActionResult Create()
    {
        return View(new CategoryEditViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CategoryEditViewModel model, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var category = await categoryService.CreateAsync(model.ToDto(), cancellationToken);
                logger.LogInformation("Category {CategoryId} {CategoryName} created by {User}",
                    category.CategoryId, model.CategoryName.Trim(), User.Identity?.Name);
                TempData["StatusMessage"] = localizer["Категорію «{0}» створено.", model.CategoryName.Trim()].Value;
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessRuleException ex)
            {
                AddErrors(ex);
            }
        }

        return View(model);
    }

    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var category = await categoryService.GetByIdAsync(id, cancellationToken);
        if (category == null)
        {
            return NotFound();
        }

        return View(CategoryEditViewModel.FromDto(category));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CategoryEditViewModel model, CancellationToken cancellationToken)
    {
        using var scope = logger.BeginScope("Editing category {CategoryId}", id);

        var category = await categoryService.GetByIdAsync(id, cancellationToken);
        if (category == null)
        {
            return NotFound();
        }

        model.CategoryId = id;
        if (ModelState.IsValid)
        {
            try
            {
                model.ApplyTo(category);
                if (!await categoryService.UpdateAsync(category, cancellationToken))
                {
                    return NotFound();
                }

                logger.LogInformation("Category {CategoryName} updated by {User}", model.CategoryName.Trim(), User.Identity?.Name);
                TempData["StatusMessage"] = localizer["Категорію «{0}» збережено.", model.CategoryName.Trim()].Value;
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessRuleException ex)
            {
                AddErrors(ex);
            }
        }

        return View(model);
    }

    public async Task<IActionResult> MarkDeleted(int id, CancellationToken cancellationToken)
    {
        var model = await GetDisplayModelAsync(id, cancellationToken);
        if (model == null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpPost]
    [ActionName("MarkDeleted")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkDeletedConfirmed(int id, CancellationToken cancellationToken)
    {
        var model = await GetDisplayModelAsync(id, cancellationToken);
        if (model == null)
        {
            return NotFound();
        }

        try
        {
            await categoryService.MarkDeletedAsync(id, cancellationToken);
            logger.LogInformation("Category {CategoryId} {CategoryName} marked as deleted by {User}", id, model.CategoryName, User.Identity?.Name);
            TempData["StatusMessage"] = localizer["Категорію «{0}» позначено на видалення, її товари заблоковано.", model.CategoryName].Value;
            return RedirectToAction(nameof(Index));
        }
        catch (BusinessRuleException ex)
        {
            AddErrors(ex);
            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restore(int id, CancellationToken cancellationToken)
    {
        var model = await GetDisplayModelAsync(id, cancellationToken);
        if (model == null)
        {
            return NotFound();
        }

        try
        {
            await categoryService.RestoreAsync(id, cancellationToken);
            logger.LogInformation("Category {CategoryId} {CategoryName} restored by {User}", id, model.CategoryName, User.Identity?.Name);
            TempData["StatusMessage"] = localizer["Категорію «{0}» відновлено. Товари лишилися заблокованими.", model.CategoryName].Value;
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
            await categoryService.DeleteAsync(id, cancellationToken);
            logger.LogInformation("Category {CategoryId} {CategoryName} deleted by {User}", id, model.CategoryName, User.Identity?.Name);
            TempData["StatusMessage"] = localizer["Категорію «{0}» видалено.", model.CategoryName].Value;
            return RedirectToAction(nameof(Index));
        }
        catch (BusinessRuleException ex)
        {
            AddErrors(ex);
            return View(model);
        }
    }

    [AcceptVerbs("GET", "POST")]
    public async Task<IActionResult> CheckDuplicate(string? categoryName, int categoryId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(categoryName))
        {
            return Json(true);
        }

        var category = new CategoryDTO { CategoryId = categoryId, CategoryName = categoryName };
        if (await categoryService.IsDuplicateAsync(category, cancellationToken))
        {

            return Json(localizer["Категорія «{0}» вже існує.", categoryName.Trim()].Value);
        }

        return Json(true);
    }

    private static List<CategoryDisplayViewModel> SortCategories(List<CategoryDisplayViewModel> categories, string? sort)
    {
        return (sort switch
        {
            "id" => categories.OrderBy(c => c.CategoryId),
            "id_desc" => categories.OrderByDescending(c => c.CategoryId),
            "name" => categories.OrderBy(c => c.CategoryName, NameComparer.Ukrainian),
            "name_desc" => categories.OrderByDescending(c => c.CategoryName, NameComparer.Ukrainian),
            _ => categories.AsEnumerable()
        }).ToList();
    }

    private void AddErrors(BusinessRuleException ex)
    {
        logger.LogInformation("Business rule violated: {Errors}", ex.Errors);
        foreach (var error in ex.Errors)
        {
            ModelState.AddModelError(string.Empty, error);
        }
    }

    private async Task<CategoryDisplayViewModel?> GetDisplayModelAsync(int id, CancellationToken cancellationToken)
    {
        var category = await categoryService.GetByIdAsync(id, cancellationToken);
        return category == null ? null : mapper.Map<CategoryDisplayViewModel>(category);
    }
}
