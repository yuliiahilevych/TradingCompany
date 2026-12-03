using System.ComponentModel.DataAnnotations;

namespace Store.Mvc.Models;

public class LoginViewModel
{
    [Display(Name = "Логін")]
    [Required(ErrorMessage = "Введіть логін.")]
    public string Login { get; set; } = string.Empty;

    [Display(Name = "Пароль")]
    [Required(ErrorMessage = "Введіть пароль.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Запам'ятати мене")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}
