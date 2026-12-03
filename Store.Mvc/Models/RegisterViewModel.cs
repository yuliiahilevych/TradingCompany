using System.ComponentModel.DataAnnotations;
using StoreBL.Users;

namespace Store.Mvc.Models;

public class RegisterViewModel
{
    [Display(Name = "Логін")]
    [Required(ErrorMessage = "Введіть логін.")]
    [StringLength(AuthService.LoginMaxLength, ErrorMessage = "Логін не може бути довшим за {1} символів.")]
    public string Login { get; set; } = string.Empty;

    [Display(Name = "Пароль")]
    [Required(ErrorMessage = "Введіть пароль.")]
    [StringLength(100, MinimumLength = AuthService.PasswordMinLength, ErrorMessage = "Пароль має містити від {2} до {1} символів.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Повторіть пароль")]
    [Required(ErrorMessage = "Повторіть пароль.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Паролі не збігаються.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
