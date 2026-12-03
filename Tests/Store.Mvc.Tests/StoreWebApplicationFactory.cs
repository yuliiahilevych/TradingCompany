using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using StoreBL.Categories;
using StoreBL.Products;
using StoreBL.Users;

namespace Store.Mvc.Tests;

/// <summary>
/// Запускає справжній Store.Mvc у пам'яті (без мережі й без бази): увесь конвеєр, маршрути, фільтри
/// й представлення працюють як у браузері, а сервіси BL замінені моками.
/// </summary>
public class StoreWebApplicationFactory : WebApplicationFactory<Program>
{
    public Mock<IProductService> ProductService { get; } = new();
    public Mock<ICategoryService> CategoryService { get; } = new();
    public Mock<IAuthService> AuthService { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:StoreDB", "Server=unused;Database=unused");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IProductService>();
            services.RemoveAll<ICategoryService>();
            services.RemoveAll<IAuthService>();
            services.AddSingleton(ProductService.Object);
            services.AddSingleton(CategoryService.Object);
            services.AddSingleton(AuthService.Object);

            services.AddAuthentication()
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });
            services.Configure<AuthenticationOptions>(options => options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName);
        });
    }

    public void ResetMocks()
    {
        ProductService.Reset();
        CategoryService.Reset();
        AuthService.Reset();
    }
}
