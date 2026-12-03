using System.Globalization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Store.Mvc.Filters;
using Store.Mvc.Interfaces;
using Store.Mvc.Localization;
using Store.Mvc.Mapping;
using Store.Mvc.Middleware;
using Store.Mvc.Security;
using StoreBL.Categories;
using StoreBL.Products;
using StoreBL.Users;
using StoreDAL.EF.DAL;
using StoreDAL.EF.Data;
using StoreDAL.EF.Interfaces;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("StoreDB");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Не задано ConnectionStrings:StoreDB. Виконайте: dotnet user-secrets set \"ConnectionStrings:StoreDB\" \"<рядок підключення>\"");
}

builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");

builder.Services.AddControllersWithViews(options =>
    {
        options.Filters.Add<LogInvalidModelStateFilter>();
    })
    .AddViewLocalization()           
    .AddDataAnnotationsLocalization(); 


builder.Services.AddOptions<MvcOptions>().Configure<IStringLocalizerFactory>((options, factory) =>
{
    var localizer = factory.Create(typeof(SharedResource));
    var messages = options.ModelBindingMessageProvider;
    messages.SetValueMustBeANumberAccessor(field => localizer["Поле «{0}» має бути числом.", field]);
    messages.SetAttemptedValueIsInvalidAccessor((value, field) => localizer["Значення «{0}» не підходить для поля «{1}».", value, field]);
    messages.SetValueMustNotBeNullAccessor(_ => localizer["Поле має бути заповнене."]);
});

builder.Services.AddAutoMapper(cfg => cfg.AddProfile<DtoToViewModelProfile>());

builder.Services.AddDbContext<TradingCompanyContext>(options => options.UseSqlServer(connectionString));

builder.Services.AddScoped<IProductDAL, ProductDAL>();
builder.Services.AddScoped<ICategoryDAL, CategoryDAL>();
builder.Services.AddScoped<IPriceHistoryDAL, PriceHistoryDAL>();
builder.Services.AddScoped<IUserDAL, UserDAL>();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IPasswordHasher, PasswordHasher>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IAuthService, AuthService>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";

        options.Cookie.Name = "Store.Auth";
        options.Cookie.HttpOnly = true;                           
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;  
        options.Cookie.SameSite = SameSiteMode.Lax;               

        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        options.SlidingExpiration = true;
    });

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IWebUserSession, CookieUserSession>();
builder.Services.AddScoped<ICurrentUser>(sp => sp.GetRequiredService<IWebUserSession>());

var app = builder.Build();

app.UseMiddleware<RequestTimingMiddleware>();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/StatusCode", "?code={0}");

app.Use(async (context, next) =>
{
    context.Response.Headers.XContentTypeOptions = "nosniff";
    await next(context);
});

app.UseHttpsRedirection();

app.UseRequestLocalization(options =>
{
    options.DefaultRequestCulture = new RequestCulture(CultureInfo.InvariantCulture, new CultureInfo(AppCultures.Ukrainian));
    options.SupportedCultures = [CultureInfo.InvariantCulture];
    options.AddSupportedUICultures(AppCultures.Supported);

    options.RequestCultureProviders =
    [
        new QueryStringRequestCultureProvider(),
        new CookieRequestCultureProvider()
    ];
});

app.UseRouting();
 
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
