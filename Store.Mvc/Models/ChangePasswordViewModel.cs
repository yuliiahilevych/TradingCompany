using System.ComponentModel.DataAnnotations;
using StoreBL.Users;

namespace Store.Mvc.Models;

public class ChangePasswordViewModel
{
    [Display(Name = "Поточний пароль")]
    [Required(ErrorMessage = "Введіть поточний пароль.")]
    [DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Display(Name = "Новий пароль")]
    [Required(ErrorMessage = "Введіть новий пароль.")]
    [StringLength(100, MinimumLength = AuthService.PasswordMinLength, ErrorMessage = "Пароль має містити від {2} до {1} символів.")]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = string.Empty;

    [Display(Name = "Повторіть новий пароль")]
    [Required(ErrorMessage = "Повторіть новий пароль.")]
    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessage = "Паролі не збігаються.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
