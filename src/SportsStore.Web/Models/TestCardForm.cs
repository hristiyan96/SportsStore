using System.ComponentModel.DataAnnotations;

namespace SportsStore.Web.Models;

public class TestCardForm
{
    public const string TestNumber = "4242424242424242";

    [Required(ErrorMessage = "Enter the test card number.")]
    [Display(Name = "Card number")]
    public string CardNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter an expiry, like 12/34.")]
    [RegularExpression(@"^(0[1-9]|1[0-2])\/\d{2}$", ErrorMessage = "Use the month and year as MM/YY.")]
    [Display(Name = "Expiry")]
    public string Expiry { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the three-digit code.")]
    [RegularExpression(@"^\d{3}$", ErrorMessage = "The security code is three digits.")]
    [Display(Name = "Security code")]
    public string Cvc { get; set; } = string.Empty;

    public static string Digits(string value)
    {
        return new string(value.Where(char.IsDigit).ToArray());
    }
}
