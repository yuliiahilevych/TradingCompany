using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using Store.Mvc.Validation;
using StoreBL.Products;
using StoreDTO;

namespace Store.Mvc.Models;

public class ProductEditViewModel
{
    public int ProductId { get; set; }

    [Display(Name = "Назва")]
    [Required(ErrorMessage = "Назва товару обов'язкова.")]
    [StringLength(ProductService.NameMaxLength, ErrorMessage = "Назва товару не може бути довшою за {1} символів.")]
    [Remote(action: "CheckDuplicate", controller: "Products", AdditionalFields = nameof(CategoryId) + "," + nameof(ProductId),
        ErrorMessage = "Такий товар уже є в цій категорії.")]
    public string ProductName { get; set; } = string.Empty;

    [Display(Name = "Вхідна ціна")]
    [Required(ErrorMessage = "Вкажіть вхідну ціну.")]
    [ProductPrice]
    public decimal? PurchasePrice { get; set; }

    [Display(Name = "Ціна продажу")]
    [Required(ErrorMessage = "Вкажіть ціну продажу.")]
    [ProductPrice]
    public decimal? SellingPrice { get; set; }

    [Display(Name = "Категорія")]
    [Required(ErrorMessage = "Виберіть категорію.")]
    public int? CategoryId { get; set; }

    [BindNever]
    [ValidateNever]
    public SelectList Categories { get; set; } = new(Array.Empty<CategoryDTO>());

    public static ProductEditViewModel FromDto(ProductDTO product)
    {
        return new ProductEditViewModel
        {
            ProductId = product.ProductId,
            ProductName = product.ProductName,
            PurchasePrice = product.PurchasePrice,
            SellingPrice = product.SellingPrice,
            CategoryId = product.CategoryId
        };
    }

    public ProductDTO ToDto()
    {
        var product = new ProductDTO();
        ApplyTo(product);
        return product;
    }

    // Переносить лише поля форми; решта (IsBlocked) залишається такою, як у базі
    public void ApplyTo(ProductDTO product)
    {
        product.ProductName = ProductName;
        product.PurchasePrice = PurchasePrice ?? 0;
        product.SellingPrice = SellingPrice ?? 0;
        product.CategoryId = CategoryId ?? 0;
    }
}
