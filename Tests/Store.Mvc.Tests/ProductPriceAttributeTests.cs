using System.ComponentModel.DataAnnotations;
using NUnit.Framework;
using Store.Mvc.Validation;
using StoreBL.Products;

namespace Store.Mvc.Tests;

[TestFixture]
public class ProductPriceAttributeTests
{
    private static ValidationResult? Validate(decimal? price)
    {
        var context = new ValidationContext(new object()) { MemberName = "PurchasePrice" };
        return new ProductPriceAttribute().GetValidationResult(price, context);
    }

    [Test]
    public void IsValid_NullAndBounds_Success()
    {
        Assert.That(Validate(null), Is.EqualTo(ValidationResult.Success));
        Assert.That(Validate(0m), Is.EqualTo(ValidationResult.Success));
        Assert.That(Validate(ProductService.MaxPrice), Is.EqualTo(ValidationResult.Success));
    }

    [Test]
    public void IsValid_OutOfBounds_ErrorWithBounds()
    {
        Assert.That(Validate(-0.01m)!.ErrorMessage, Is.EqualTo("Ціна має бути в межах 0–99999999.99."));
        Assert.That(Validate(ProductService.MaxPrice + 0.01m)!.MemberNames, Is.EqualTo(new[] { "PurchasePrice" }));
    }
}
