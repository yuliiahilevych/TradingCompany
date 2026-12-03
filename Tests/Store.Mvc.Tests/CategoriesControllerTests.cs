using System.Security.Claims;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;
using Moq;
using NUnit.Framework;
using Store.Mvc.Controllers;
using Store.Mvc.Mapping;
using Store.Mvc.Models;
using StoreBL.Categories;
using StoreBL.Exceptions;
using StoreDTO;

namespace Store.Mvc.Tests;

[TestFixture]
public class CategoriesControllerTests
{
    private Mock<ICategoryService> _service = null!;
    private FakeLogger<CategoriesController> _logger = null!;
    private CategoriesController _controller = null!;

    [SetUp]
    public void SetUp()
    {
        _service = new Mock<ICategoryService>();
        _service.Setup(s => s.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new CategoryDTO { CategoryId = 1, CategoryName = "Toys", IsDeleted = true });

        var mapper = new MapperConfiguration(cfg => cfg.AddProfile<DtoToViewModelProfile>(), NullLoggerFactory.Instance)
            .CreateMapper();
        _logger = new FakeLogger<CategoriesController>();
        _controller = new CategoriesController(_service.Object, mapper, _logger,
            new KeyStringLocalizer<CategoriesController>());

        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "manager")], "Test"))
        };
        _controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        _controller.TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>());
    }

    [TearDown]
    public void TearDown()
    {
        _controller.Dispose();
    }

    [Test]
    public async Task Index_ReturnsMappedCategories()
    {
        _service.Setup(s => s.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new CategoryDTO { CategoryId = 1, CategoryName = "Toys", Description = "d" }]);

        var result = await _controller.Index(null, CancellationToken.None);

        var model = (CategoryIndexViewModel)((ViewResult)result).Model!;
        Assert.That(model.Categories.Single().CategoryName, Is.EqualTo("Toys"));
        Assert.That(model.Categories.Single().Description, Is.EqualTo("d"));
    }

    // Порядок літер: Г, Ґ, Д, Е, Є, И, І, Ї, Й; регістр не враховується
    [TestCase(null, new[] { 9, 1, 8, 2, 7, 3, 6, 4, 5 })]
    [TestCase("unknown", new[] { 9, 1, 8, 2, 7, 3, 6, 4, 5 })]
    [TestCase("id", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 })]
    [TestCase("id_desc", new[] { 9, 8, 7, 6, 5, 4, 3, 2, 1 })]
    [TestCase("name", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 })]
    [TestCase("name_desc", new[] { 9, 8, 7, 6, 5, 4, 3, 2, 1 })]
    public async Task Index_Sort_OrdersCategories(string? sort, int[] expectedIds)
    {
        string[] names = ["гра", "Ґудзик", "дім", "Екран", "єнот", "Иній", "ікра", "Їжа", "йод"];
        _service.Setup(s => s.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { 9, 1, 8, 2, 7, 3, 6, 4, 5 }
                .Select(id => new CategoryDTO { CategoryId = id, CategoryName = names[id - 1] }).ToList());

        var result = await _controller.Index(sort, CancellationToken.None);

        var model = (CategoryIndexViewModel)((ViewResult)result).Model!;
        Assert.That(model.Categories.Select(c => c.CategoryId), Is.EqualTo(expectedIds));
    }

    [Test]
    public async Task AllActionsWithId_MissingCategory_ReturnNotFound()
    {
        IActionResult[] results =
        [
            await _controller.Details(99, CancellationToken.None),
            await _controller.Edit(99, CancellationToken.None),
            await _controller.Edit(99, new CategoryEditViewModel(), CancellationToken.None),
            await _controller.MarkDeletedConfirmed(99, CancellationToken.None),
            await _controller.Restore(99, CancellationToken.None),
            await _controller.MarkDeleted(99, CancellationToken.None),
            await _controller.Delete(99, CancellationToken.None),
            await _controller.DeleteConfirmed(99, CancellationToken.None)
        ];

        Assert.That(results, Is.All.InstanceOf<NotFoundResult>());
    }

    [Test]
    public async Task Create_Valid_CreatesCategoryRedirectsAndLogs()
    {
        _service.Setup(s => s.CreateAsync(It.IsAny<CategoryDTO>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CategoryDTO { CategoryId = 7 });

        var result = await _controller.Create(new CategoryEditViewModel { CategoryName = " Books " }, CancellationToken.None);

        Assert.That(result, Is.InstanceOf<RedirectToActionResult>());
        Assert.That(_controller.TempData["StatusMessage"], Is.EqualTo("Категорію «Books» створено."));
        Assert.That(_logger.LatestRecord.GetStructuredStateValue("CategoryId"), Is.EqualTo("7"));
        Assert.That(_logger.LatestRecord.GetStructuredStateValue("User"), Is.EqualTo("manager"));
    }

    [Test]
    public async Task Create_InvalidModelState_DoesNotCallService()
    {
        _controller.ModelState.AddModelError(nameof(CategoryEditViewModel.CategoryName), "Назва категорії обов'язкова.");

        var result = await _controller.Create(new CategoryEditViewModel(), CancellationToken.None);

        Assert.That(result, Is.InstanceOf<ViewResult>());
        _service.Verify(s => s.CreateAsync(It.IsAny<CategoryDTO>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Edit_Valid_ChangesNameAndKeepsIsDeleted()
    {
        CategoryDTO? saved = null;
        _service.Setup(s => s.UpdateAsync(It.IsAny<CategoryDTO>(), It.IsAny<CancellationToken>()))
            .Callback((CategoryDTO c, CancellationToken _) => saved = c)
            .ReturnsAsync(true);

        await _controller.Edit(1, new CategoryEditViewModel { CategoryName = "New", Description = "d" }, CancellationToken.None);

        Assert.That(saved!.CategoryId, Is.EqualTo(1));
        Assert.That(saved.CategoryName, Is.EqualTo("New"));
        Assert.That(saved.Description, Is.EqualTo("d"));
        Assert.That(saved.IsDeleted, Is.True);
    }

    [Test]
    public async Task MarkDeleted_Get_ShowsConfirmationAndDoesNotCallService()
    {
        var result = await _controller.MarkDeleted(1, CancellationToken.None);

        var model = (CategoryDisplayViewModel)((ViewResult)result).Model!;
        Assert.That(model.CategoryName, Is.EqualTo("Toys"));
        _service.Verify(s => s.MarkDeletedAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task MarkDeletedConfirmed_CallsServiceAndRedirectsToList()
    {
        var result = await _controller.MarkDeletedConfirmed(1, CancellationToken.None);

        Assert.That(((RedirectToActionResult)result).ActionName, Is.EqualTo(nameof(CategoriesController.Index)));
        Assert.That(_controller.TempData["StatusMessage"], Is.EqualTo("Категорію «Toys» позначено на видалення, її товари заблоковано."));
        _service.Verify(s => s.MarkDeletedAsync(1, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Restore_CallsServiceAndRedirectsToList()
    {
        var result = await _controller.Restore(1, CancellationToken.None);

        Assert.That(((RedirectToActionResult)result).ActionName, Is.EqualTo(nameof(CategoriesController.Index)));
        Assert.That(_controller.TempData["StatusMessage"], Is.EqualTo("Категорію «Toys» відновлено. Товари лишилися заблокованими."));
        _service.Verify(s => s.RestoreAsync(1, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task MarkDeletedConfirmed_BusinessRuleError_ShowsConfirmationAgain()
    {
        _service.Setup(s => s.MarkDeletedAsync(1, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new BusinessRuleException("Не можна."));

        var result = await _controller.MarkDeletedConfirmed(1, CancellationToken.None);

        Assert.That(((ViewResult)result).Model, Is.InstanceOf<CategoryDisplayViewModel>());
        Assert.That(_controller.ModelState[string.Empty]!.Errors[0].ErrorMessage, Is.EqualTo("Не можна."));
    }

    [Test]
    public async Task Restore_BusinessRuleError_RedirectsToListWithErrorInTempData()
    {
        _service.Setup(s => s.RestoreAsync(1, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new BusinessRuleException("Не можна."));

        var result = await _controller.Restore(1, CancellationToken.None);

        Assert.That(result, Is.InstanceOf<RedirectToActionResult>());
        Assert.That(_controller.TempData["ErrorMessage"], Is.EqualTo("Не можна."));
        Assert.That(_controller.TempData["StatusMessage"], Is.Null);
    }

    // Зміна даних — лише POST з токеном: GET-дії Restore немає
    [TestCase(nameof(CategoriesController.Restore))]
    public void RowAction_IsSinglePostActionWithAntiforgeryToken(string action)
    {
        var method = typeof(CategoriesController).GetMethods().Single(m => m.Name == action);

        Assert.That(method.GetCustomAttributes(typeof(HttpPostAttribute), false), Is.Not.Empty);
        Assert.That(method.GetCustomAttributes(typeof(ValidateAntiForgeryTokenAttribute), false), Is.Not.Empty);
    }

    [Test]
    public async Task DeleteConfirmed_CategoryWithProducts_ShowsConfirmationWithError()
    {
        _service.Setup(s => s.DeleteAsync(1, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new BusinessRuleException("У категорії є товари (3)."));

        var result = await _controller.DeleteConfirmed(1, CancellationToken.None);

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(_controller.ModelState[string.Empty]!.Errors[0].ErrorMessage, Does.Contain("є товари"));
    }

    [TestCase("Toys", true, "Категорія «Toys» вже існує.")]
    [TestCase("Books", false, true)]
    public async Task CheckDuplicate_ReturnsTrueOrErrorText(string name, bool isDuplicate, object expected)
    {
        _service.Setup(s => s.IsDuplicateAsync(It.IsAny<CategoryDTO>(), It.IsAny<CancellationToken>())).ReturnsAsync(isDuplicate);

        var result = await _controller.CheckDuplicate(name, 0, CancellationToken.None);

        Assert.That(((JsonResult)result).Value, Is.EqualTo(expected));
    }
}
