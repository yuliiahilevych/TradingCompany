using System.Security.Claims;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;
using Moq;
using NUnit.Framework;
using Store.Mvc.Controllers;
using Store.Mvc.Mapping;
using Store.Mvc.Models;
using StoreBL.Categories;
using StoreBL.Exceptions;
using StoreBL.Products;
using StoreDTO;

namespace Store.Mvc.Tests;

[TestFixture]
public class ProductsControllerTests
{
    private Mock<IProductService> _productService = null!;
    private Mock<ICategoryService> _categoryService = null!;
    private FakeLogger<ProductsController> _logger = null!;
    private ProductsController _controller = null!;

    [SetUp]
    public void SetUp()
    {
        _productService = new Mock<IProductService>();
        _categoryService = new Mock<ICategoryService>();
        _categoryService.Setup(s => s.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            [
                new CategoryDTO { CategoryId = 1, CategoryName = "Toys" },
                new CategoryDTO { CategoryId = 2, CategoryName = "Old", IsDeleted = true }
            ]);
        _productService.Setup(s => s.GetByIdAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new ProductDTO
            {
                ProductId = 5, ProductName = "Lego", CategoryId = 1, PurchasePrice = 100, SellingPrice = 150, IsBlocked = true
            });

        var mapper = new MapperConfiguration(cfg => cfg.AddProfile<DtoToViewModelProfile>(), NullLoggerFactory.Instance)
            .CreateMapper();
        _logger = new FakeLogger<ProductsController>();

        _controller = new ProductsController(_productService.Object, _categoryService.Object, mapper, _logger,
            new KeyStringLocalizer<ProductsController>());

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

    private static ProductEditViewModel ValidModel() =>
        new() { ProductName = " Puzzle ", CategoryId = 1, PurchasePrice = 10.5m, SellingPrice = 20m };

    private void SetupSearch()
    {
        _productService.Setup(s => s.SearchAsync(It.IsAny<string?>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            [
                new ProductDTO { ProductId = 1, ProductName = "Ball", CategoryId = 1, PurchasePrice = 30, SellingPrice = 40 },
                new ProductDTO { ProductId = 2, ProductName = "Car", CategoryId = 2, PurchasePrice = 10, SellingPrice = 90, IsBlocked = true },
                new ProductDTO { ProductId = 3, ProductName = "Doll", CategoryId = 99, PurchasePrice = 20, SellingPrice = 60 }
            ]);
    }

    [Test]
    public async Task Index_ReturnsProductsWithCategoryNamesAndPassesFilters()
    {
        SetupSearch();

        var result = await _controller.Index("a", 1, null, CancellationToken.None);

        var model = (ProductIndexViewModel)((ViewResult)result).Model!;
        Assert.That(model.Products.Select(p => p.CategoryName), Is.EqualTo(new[] { "Toys", "Old", "—" }));
        Assert.That(model.Search, Is.EqualTo("a"));
        Assert.That(model.CategoryId, Is.EqualTo(1));
        _productService.Verify(s => s.SearchAsync("a", 1, It.IsAny<CancellationToken>()), Times.Once);
        Assert.That(_logger.LatestRecord.Level, Is.EqualTo(LogLevel.Debug));
    }

    [TestCase(null, new[] { 1, 2, 3 })]
    [TestCase("unknown", new[] { 1, 2, 3 })]
    [TestCase("id_desc", new[] { 3, 2, 1 })]
    [TestCase("name", new[] { 1, 2, 3 })]
    [TestCase("name_desc", new[] { 3, 2, 1 })]
    [TestCase("category", new[] { 3, 2, 1 })]
    [TestCase("purchase", new[] { 2, 3, 1 })]
    [TestCase("selling_desc", new[] { 2, 3, 1 })]
    [TestCase("status_desc", new[] { 2, 1, 3 })]
    public async Task Index_Sort_OrdersProducts(string? sort, int[] expectedIds)
    {
        SetupSearch();

        var result = await _controller.Index(null, null, sort, CancellationToken.None);

        var model = (ProductIndexViewModel)((ViewResult)result).Model!;
        Assert.That(model.Products.Select(p => p.ProductId), Is.EqualTo(expectedIds));
    }

    // Порядок літер: Г, Ґ, Д, Е, Є, И, І, Ї, Й; регістр не враховується
    [TestCase("name", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 })]
    [TestCase("name_desc", new[] { 9, 8, 7, 6, 5, 4, 3, 2, 1 })]
    public async Task Index_SortByName_UsesUkrainianAlphabetIgnoringCase(string sort, int[] expectedIds)
    {
        string[] names = ["гра", "Ґудзик", "дім", "Екран", "єнот", "Иній", "ікра", "Їжа", "йод"];
        _productService.Setup(s => s.SearchAsync(It.IsAny<string?>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { 9, 1, 8, 2, 7, 3, 6, 4, 5 }
                .Select(id => new ProductDTO { ProductId = id, ProductName = names[id - 1], CategoryId = 1 }).ToList());

        var result = await _controller.Index(null, null, sort, CancellationToken.None);

        var model = (ProductIndexViewModel)((ViewResult)result).Model!;
        Assert.That(model.Products.Select(p => p.ProductId), Is.EqualTo(expectedIds));
    }

    [Test]
    public async Task AllActionsWithId_MissingProduct_ReturnNotFound()
    {
        IActionResult[] results =
        [
            await _controller.Details(999, CancellationToken.None),
            await _controller.Edit(999, CancellationToken.None),
            await _controller.Edit(999, ValidModel(), CancellationToken.None),
            await _controller.Block(999, CancellationToken.None),
            await _controller.Unblock(999, CancellationToken.None),
            await _controller.Delete(999, CancellationToken.None),
            await _controller.DeleteConfirmed(999, CancellationToken.None),
            await _controller.History(999, CancellationToken.None)
        ];

        Assert.That(results, Is.All.InstanceOf<NotFoundResult>());
    }

    [Test]
    public async Task Details_ExistingProduct_ReturnsDisplayModel()
    {
        var result = await _controller.Details(5, CancellationToken.None);

        var model = (ProductDisplayViewModel)((ViewResult)result).Model!;
        Assert.That(model.ProductName, Is.EqualTo("Lego"));
        Assert.That(model.CategoryName, Is.EqualTo("Toys"));
    }

    [Test]
    public async Task Create_Get_OffersOnlyActiveCategories()
    {
        var result = await _controller.Create((int?)null, CancellationToken.None);

        var model = (ProductEditViewModel)((ViewResult)result).Model!;
        Assert.That(model.Categories.Select(c => c.Text), Is.EqualTo(new[] { "Toys" }));
    }

    [Test]
    public async Task Create_Valid_CreatesProductRedirectsAndLogs()
    {
        _productService.Setup(s => s.CreateAsync(It.IsAny<ProductDTO>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProductDTO { ProductId = 7 });

        var result = await _controller.Create(ValidModel(), CancellationToken.None);

        Assert.That(((RedirectToActionResult)result).ActionName, Is.EqualTo(nameof(ProductsController.Index)));
        Assert.That(_controller.TempData["StatusMessage"], Is.EqualTo("Товар «Puzzle» створено."));
        _productService.Verify(s => s.CreateAsync(
            It.Is<ProductDTO>(p => p.ProductName == " Puzzle " && p.CategoryId == 1 && p.PurchasePrice == 10.5m && p.SellingPrice == 20m),
            It.IsAny<CancellationToken>()), Times.Once);

        // Структурований запис: значення доступні за іменами з шаблону повідомлення
        var record = _logger.LatestRecord;
        Assert.That(record.Level, Is.EqualTo(LogLevel.Information));
        Assert.That(record.GetStructuredStateValue("ProductId"), Is.EqualTo("7"));
        Assert.That(record.GetStructuredStateValue("User"), Is.EqualTo("manager"));
    }

    [Test]
    public async Task Create_InvalidModelState_ReturnsSameViewAndDoesNotCallService()
    {
        var model = new ProductEditViewModel { ProductName = "" };
        _controller.ModelState.AddModelError(nameof(ProductEditViewModel.ProductName), "Назва товару обов'язкова.");

        var result = await _controller.Create(model, CancellationToken.None);

        var view = (ViewResult)result;
        Assert.That(view.Model, Is.SameAs(model));
        Assert.That(model.Categories.Count(), Is.EqualTo(1), "Список категорій заповнюється знову");
        _productService.Verify(s => s.CreateAsync(It.IsAny<ProductDTO>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Create_BusinessRuleError_GoesToModelState()
    {
        _productService.Setup(s => s.CreateAsync(It.IsAny<ProductDTO>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new BusinessRuleException("Товар \"Puzzle\" вже є в цій категорії."));

        var result = await _controller.Create(ValidModel(), CancellationToken.None);

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(_controller.ModelState[string.Empty]!.Errors[0].ErrorMessage, Does.Contain("вже є в цій категорії"));
        Assert.That(_controller.TempData["StatusMessage"], Is.Null);
    }

    [Test]
    public async Task Edit_Get_FillsFormFromProduct()
    {
        var result = await _controller.Edit(5, CancellationToken.None);

        var model = (ProductEditViewModel)((ViewResult)result).Model!;
        Assert.That(model.ProductId, Is.EqualTo(5));
        Assert.That(model.PurchasePrice, Is.EqualTo(100m));
        Assert.That(model.SellingPrice, Is.EqualTo(150m));
        Assert.That(model.CategoryId, Is.EqualTo(1));
    }

    [Test]
    public async Task Edit_Valid_ChangesPricesAndKeepsIsBlocked()
    {
        ProductDTO? saved = null;
        _productService.Setup(s => s.UpdateAsync(It.IsAny<ProductDTO>(), It.IsAny<CancellationToken>()))
            .Callback((ProductDTO p, CancellationToken _) => saved = p)
            .ReturnsAsync(true);

        var result = await _controller.Edit(5, ValidModel(), CancellationToken.None);

        Assert.That(result, Is.InstanceOf<RedirectToActionResult>());
        Assert.That(saved!.ProductId, Is.EqualTo(5), "Id береться з маршруту");
        Assert.That(saved.PurchasePrice, Is.EqualTo(10.5m));
        Assert.That(saved.IsBlocked, Is.True, "Поля, якого немає у формі, редагування не змінює");
    }

    [Test]
    public async Task Edit_ProductDeletedMeanwhile_ReturnsNotFound()
    {
        _productService.Setup(s => s.UpdateAsync(It.IsAny<ProductDTO>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);

        Assert.That(await _controller.Edit(5, ValidModel(), CancellationToken.None), Is.InstanceOf<NotFoundResult>());
    }

    [Test]
    public async Task Block_BlocksRedirectsToListAndLogs()
    {
        var result = await _controller.Block(5, CancellationToken.None);

        Assert.That(((RedirectToActionResult)result).ActionName, Is.EqualTo(nameof(ProductsController.Index)));
        Assert.That(_controller.TempData["StatusMessage"], Is.EqualTo("Товар «Lego» заблоковано."));
        Assert.That(_controller.TempData["ErrorMessage"], Is.Null);
        _productService.Verify(s => s.BlockAsync(5, It.IsAny<CancellationToken>()), Times.Once);
        Assert.That(_logger.LatestRecord.GetStructuredStateValue("ProductId"), Is.EqualTo("5"));
    }

    [Test]
    public async Task Unblock_UnblocksAndRedirectsToList()
    {
        var result = await _controller.Unblock(5, CancellationToken.None);

        Assert.That(((RedirectToActionResult)result).ActionName, Is.EqualTo(nameof(ProductsController.Index)));
        Assert.That(_controller.TempData["StatusMessage"], Is.EqualTo("Товар «Lego» розблоковано."));
        _productService.Verify(s => s.UnblockAsync(5, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Unblock_CategoryMarkedDeleted_RedirectsToListWithErrorInTempData()
    {
        _productService.Setup(s => s.UnblockAsync(5, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new BusinessRuleException("Категорію товару позначено на видалення."));

        var result = await _controller.Unblock(5, CancellationToken.None);

        Assert.That(((RedirectToActionResult)result).ActionName, Is.EqualTo(nameof(ProductsController.Index)));
        Assert.That(_controller.TempData["ErrorMessage"], Is.EqualTo("Категорію товару позначено на видалення."));
        Assert.That(_controller.TempData["StatusMessage"], Is.Null);
    }

    [TestCase(nameof(ProductsController.Block))]
    [TestCase(nameof(ProductsController.Unblock))]
    public void RowAction_IsSinglePostActionWithAntiforgeryToken(string action)
    {
        var method = typeof(ProductsController).GetMethods().Single(m => m.Name == action);

        Assert.That(method.GetCustomAttributes(typeof(HttpPostAttribute), false), Is.Not.Empty);
        Assert.That(method.GetCustomAttributes(typeof(ValidateAntiForgeryTokenAttribute), false), Is.Not.Empty);
    }

    [Test]
    public async Task DeleteConfirmed_DeletesAndRedirects()
    {
        var result = await _controller.DeleteConfirmed(5, CancellationToken.None);

        Assert.That(result, Is.InstanceOf<RedirectToActionResult>());
        _productService.Verify(s => s.DeleteAsync(5, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task DeleteConfirmed_BusinessRuleError_ShowsConfirmationAgain()
    {
        _productService.Setup(s => s.DeleteAsync(5, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new BusinessRuleException("Спочатку заблокуйте товар, а потім видаляйте."));

        var result = await _controller.DeleteConfirmed(5, CancellationToken.None);

        Assert.That(result, Is.InstanceOf<ViewResult>());
        Assert.That(_controller.ModelState.IsValid, Is.False);
    }

    [Test]
    public async Task History_ReturnsMappedRecords()
    {
        _productService.Setup(s => s.GetPriceHistoryAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new PriceHistoryDTO { OldSellingPrice = 100, NewSellingPrice = 150 }]);

        var result = await _controller.History(5, CancellationToken.None);

        var model = (PriceHistoryViewModel)((ViewResult)result).Model!;
        Assert.That(model.ProductName, Is.EqualTo("Lego"));
        Assert.That(model.History.Single().NewSellingPrice, Is.EqualTo(150m));
    }

    [TestCase("Lego", true, "Товар «Lego» вже є в цій категорії.")]
    [TestCase("Puzzle", false, true)]
    [TestCase("  ", true, true)]
    public async Task CheckDuplicate_ReturnsTrueOrErrorText(string name, bool isDuplicate, object expected)
    {
        _productService.Setup(s => s.IsDuplicateAsync(It.IsAny<ProductDTO>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(isDuplicate);

        var result = await _controller.CheckDuplicate(name, 1, 0, CancellationToken.None);

        Assert.That(((JsonResult)result).Value, Is.EqualTo(expected));
    }
}
