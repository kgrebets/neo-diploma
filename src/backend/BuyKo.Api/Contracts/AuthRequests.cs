using System.ComponentModel.DataAnnotations;

namespace BuyKo.Api.Contracts;

/// <summary>POST /api/v1/auth/login body. Error messages are shown to users as is.</summary>
public sealed class LoginRequest
{
    [Required(ErrorMessage = "Вкажіть email")]
    [MaxLength(254, ErrorMessage = "Email задовгий")]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "Вкажіть пароль")]
    [MaxLength(100, ErrorMessage = "Пароль задовгий")]
    public string Password { get; init; } = string.Empty;
}

/// <summary>POST /api/v1/auth/register body. Error messages are shown to users as is.</summary>
public sealed class RegisterRequest
{
    public const int PasswordMinLength = 8;

    [Required(ErrorMessage = "Вкажіть email")]
    [EmailAddress(ErrorMessage = "Некоректний email")]
    [MaxLength(254, ErrorMessage = "Email задовгий")]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "Вкажіть пароль")]
    [StringLength(100, MinimumLength = PasswordMinLength, ErrorMessage = "Пароль має містити від 8 до 100 символів")]
    [RegularExpression(@"^(?=.*\p{L})(?=.*\d).+$", ErrorMessage = "Пароль має містити хоча б одну літеру й одну цифру")]
    public string Password { get; init; } = string.Empty;

    [Required(ErrorMessage = "Вкажіть ім'я")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Ім'я має містити від 2 до 50 символів")]
    public string Name { get; init; } = string.Empty;
}
