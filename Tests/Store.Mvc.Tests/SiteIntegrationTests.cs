using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Moq;
using NUnit.Framework;
using StoreDTO;

namespace Store.Mvc.Tests;

[TestFixture]
public class SiteIntegrationTests
{
    private const string EnglishCultureCookie = ".AspNetCore.Culture=c%3Den-US%7Cuic%3Den-US";

    private StoreWebApplicationFactory _factory = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        _factory = new StoreWebApplicationFactory();
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _factory.Dispose();
    }

    [SetUp]
    public void SetUp()
    {
        _factory.ResetMocks();
        _factory.CategoryService.Setup(s => s.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => [new CategoryDTO { CategoryId = 1, CategoryName = "Toys" }]);
        _factory.ProductService.Setup(s => s.SearchAsync(It.IsAny<string?>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => [new ProductDTO { ProductId = 5, ProductName = "Lego", CategoryId = 1, PurchasePrice = 100.5m, SellingPrice = 150 }]);
    }

    private HttpClient CreateClient(string? user = null, bool english = false)
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        if (user != null)
        {
            client.DefaultRequestHeaders.Add(TestAuthHandler.UserHeader, user);
        }

        if (english)
        {
            client.DefaultRequestHeaders.Add("Cookie", EnglishCultureCookie);
        }

        return client;
    }

    private static async Task<string> ReadHtmlAsync(HttpResponseMessage response)
    {
        return WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
    }

    private static string GetAntiforgeryToken(string html)
    {
        return Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
    }

    [Test]
    public async Task GetProducts_DefaultCulture_UkrainianTextAndDecimalPoint()
    {
        //Arrange
        using var client = CreateClient(user: TestAuthHandler.ManagerLogin);

        //Act
        var response = await client.GetAsync("/Products");
        var html = await ReadHtmlAsync(response);

        //Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(html, Does.Contain("<html lang=\"uk\">"));
        Assert.That(html, Does.Contain("Знайдено товарів: 1"));
        Assert.That(html, Does.Contain("100.50"));
    }

    [Test]
    public async Task GetProducts_EnglishCookie_EnglishTextAndDecimalPoint()
    {
        using var client = CreateClient(user: TestAuthHandler.ManagerLogin, english: true);

        var html = await ReadHtmlAsync(await client.GetAsync("/Products"));

        Assert.That(html, Does.Contain("<html lang=\"en\">"));
        Assert.That(html, Does.Contain("Products found: 1"));
        Assert.That(html, Does.Contain("100.50"), "Культура чисел інваріантна обома мовами");
    }

    [Test]
    public async Task GetProducts_CultureInQueryString_OverridesDefault()
    {
        using var client = CreateClient(user: TestAuthHandler.ManagerLogin);

        var html = await ReadHtmlAsync(await client.GetAsync("/Products?culture=en-US"));

        Assert.That(html, Does.Contain("Products found: 1"));
    }

    [Test]
    public async Task GetAbout_EnglishCookie_EnglishPage()
    {
        using var client = CreateClient(english: true);

        var html = await ReadHtmlAsync(await client.GetAsync("/Home/About"));

        Assert.That(html, Does.Contain("The application consists of layers:"));
    }

    [Test]
    public async Task PostLogout_English_StatusMessageOnNextPageIsTranslated()
    {
        using var client = CreateClient(user: TestAuthHandler.ManagerLogin, english: true);
        var page = await client.GetStringAsync("/");

        var response = await client.PostAsync("/Account/Logout", new FormUrlEncodedContent(
            new Dictionary<string, string> { ["__RequestVerificationToken"] = GetAntiforgeryToken(page) }));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(await ReadHtmlAsync(await client.GetAsync("/")), Does.Contain("You have signed out."));
    }

    [Test]
    public async Task AnyResponse_HasNoSniffHeader()
    {
        using var client = CreateClient();

        var response = await client.GetAsync("/");

        Assert.That(response.Headers.GetValues("X-Content-Type-Options"), Is.EqualTo(new[] { "nosniff" }));
    }

    [Test]
    public async Task GetDetails_MissingProduct_ShowsNotFoundPage()
    {
        using var client = CreateClient(user: TestAuthHandler.ManagerLogin);

        var response = await client.GetAsync("/Products/Details/999999");
        var html = await ReadHtmlAsync(response);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(html, Does.Contain("Сторінку не знайдено"));
        Assert.That(html, Does.Contain("/Products/Details/999999"));
    }

    [Test]
    public async Task GetProducts_ServiceThrows_ShowsErrorPageWithRequestId()
    {
        _factory.ProductService.Setup(s => s.SearchAsync(It.IsAny<string?>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("secret details"));
        using var client = CreateClient(user: TestAuthHandler.ManagerLogin);

        var response = await client.GetAsync("/Products");
        var html = await ReadHtmlAsync(response);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.InternalServerError));
        Assert.That(html, Does.Contain("Ідентифікатор запиту"));
        Assert.That(html, Does.Not.Contain("secret details"));
    }

    [Test]
    public async Task GetCreate_Anonymous_RedirectsToLogin()
    {
        using var client = CreateClient();

        var response = await client.GetAsync("/Products/Create");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(response.Headers.Location!.AbsolutePath, Is.EqualTo("/Account/Login"));
    }

    [Test]
    public async Task GetCreate_Seller_RedirectsToAccessDenied()
    {
        using var client = CreateClient(user: "seller");

        var response = await client.GetAsync("/Products/Create");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(response.Headers.Location!.AbsolutePath, Is.EqualTo("/Account/AccessDenied"));
    }

    [Test]
    public async Task GetCreate_ManagerInEnglish_LabelsAndValidationMessagesAreTranslated()
    {
        using var client = CreateClient(user: TestAuthHandler.ManagerLogin, english: true);

        var html = await ReadHtmlAsync(await client.GetAsync("/Products/Create"));

        Assert.That(html, Does.Contain(">Purchase price</label>"));
        Assert.That(html, Does.Contain("data-val-required=\"The product name is required.\""));
        Assert.That(html, Does.Contain("data-val-number=\"The field \"Purchase price\" must be a number.\""));
        Assert.That(html, Does.Contain("The price must be between 0 and 99999999.99."));
    }

    [Test]
    public async Task PostCreate_DecimalWithPoint_BindsPrices()
    {
        ProductDTO? created = null;
        _factory.ProductService.Setup(s => s.CreateAsync(It.IsAny<ProductDTO>(), It.IsAny<CancellationToken>()))
            .Callback((ProductDTO product, CancellationToken _) => created = product)
            .ReturnsAsync(new ProductDTO { ProductId = 10 });
        using var client = CreateClient(user: TestAuthHandler.ManagerLogin);
        var form = await client.GetStringAsync("/Products/Create");

        var response = await client.PostAsync("/Products/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = GetAntiforgeryToken(form),
            ["ProductName"] = "Car",
            ["CategoryId"] = "1",
            ["PurchasePrice"] = "8.5",
            ["SellingPrice"] = "12.75"
        }));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(created!.PurchasePrice, Is.EqualTo(8.5m));
        Assert.That(created.SellingPrice, Is.EqualTo(12.75m));
    }

    [Test]
    public async Task PostCreate_EmptyNameAndNegativePrice_ShowsMessagesAndDoesNotCallService()
    {
        using var client = CreateClient(user: TestAuthHandler.ManagerLogin);
        var form = await client.GetStringAsync("/Products/Create");

        var response = await client.PostAsync("/Products/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = GetAntiforgeryToken(form),
            ["ProductName"] = "",
            ["CategoryId"] = "1",
            ["PurchasePrice"] = "-1",
            ["SellingPrice"] = "20"
        }));
        var html = await ReadHtmlAsync(response);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(html, Does.Contain(">Назва товару обов'язкова.</span>"));
        Assert.That(html, Does.Contain(">Ціна має бути в межах 0–99999999.99.</span>"));
        _factory.ProductService.Verify(s => s.CreateAsync(It.IsAny<ProductDTO>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task PostCreate_WithoutAntiforgeryToken_ReturnsBadRequest()
    {
        using var client = CreateClient(user: TestAuthHandler.ManagerLogin);

        var response = await client.PostAsync("/Products/Create", new FormUrlEncodedContent(
            new Dictionary<string, string> { ["ProductName"] = "Car", ["CategoryId"] = "1" }));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        _factory.ProductService.Verify(s => s.CreateAsync(It.IsAny<ProductDTO>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
