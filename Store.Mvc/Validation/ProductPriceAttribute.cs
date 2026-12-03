using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.Extensions.Localization;
using Store.Mvc.Localization;
using StoreBL.Products;

namespace Store.Mvc.Validation;

// Ціна товару в межах 0 … ProductService.MaxPrice. Звичайний [Range] не підходить:
// decimal не може бути параметром атрибута, тож константу з BL йому не передати.
[AttributeUsage(AttributeTargets.Property)]
public class ProductPriceAttribute : ValidationAttribute, IClientModelValidator
{
    public const decimal MinPrice = 0m;

    public const string MessageFormat = "Ціна має бути в межах {0}–{1:0.00}.";

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not decimal price)
        {
            return ValidationResult.Success;
        }

        if (price < MinPrice || price > ProductService.MaxPrice)
        {
            return new ValidationResult(GetMessage(validationContext.GetService<IStringLocalizer<SharedResource>>()),
                validationContext.MemberName == null ? null : [validationContext.MemberName]);
        }

        return ValidationResult.Success;
    }

    public void AddValidation(ClientModelValidationContext context)
    {
        context.Attributes.TryAdd("data-val", "true");
        context.Attributes["data-val-range"] = GetMessage(
            context.ActionContext.HttpContext.RequestServices.GetService<IStringLocalizer<SharedResource>>());
        context.Attributes["data-val-range-min"] = MinPrice.ToString(CultureInfo.InvariantCulture);
        context.Attributes["data-val-range-max"] = ProductService.MaxPrice.ToString(CultureInfo.InvariantCulture);
    }

    private static string GetMessage(IStringLocalizer? localizer)
    {
        if (localizer != null)
        {
            return localizer[MessageFormat, MinPrice, ProductService.MaxPrice].Value;
        }

        return string.Format(CultureInfo.InvariantCulture, MessageFormat, MinPrice, ProductService.MaxPrice);
    }
}
