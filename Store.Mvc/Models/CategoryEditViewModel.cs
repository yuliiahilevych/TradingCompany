using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using StoreBL.Categories;
using StoreDTO;

namespace Store.Mvc.Models;

public class CategoryEditViewModel
{
    public int CategoryId { get; set; }

    [Display(Name = "Назва")]
    [Required(ErrorMessage = "Назва категорії обов'язкова.")]
    [StringLength(CategoryService.NameMaxLength, ErrorMessage = "Назва категорії не може бути довшою за {1} символів.")]
    [Remote(action: "CheckDuplicate", controller: "Categories", AdditionalFields = nameof(CategoryId),
        ErrorMessage = "Така категорія вже існує.")]
    public string CategoryName { get; set; } = string.Empty;

    [Display(Name = "Опис")]
    [StringLength(CategoryService.DescriptionMaxLength, ErrorMessage = "Опис не може бути довшим за {1} символів.")]
    public string? Description { get; set; }

    public static CategoryEditViewModel FromDto(CategoryDTO category)
    {
        return new CategoryEditViewModel
        {
            CategoryId = category.CategoryId,
            CategoryName = category.CategoryName,
            Description = category.Description
        };
    }

    public CategoryDTO ToDto()
    {
        var category = new CategoryDTO();
        ApplyTo(category);
        return category;
    }

    // Переносить лише поля форми; решта (IsDeleted) залишається такою, як у базі
    public void ApplyTo(CategoryDTO category)
    {
        category.CategoryName = CategoryName;
        category.Description = Description;
    }
}
