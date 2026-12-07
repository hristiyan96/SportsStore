using System.ComponentModel.DataAnnotations;
using SportsStore.Services.Partnerships;

namespace SportsStore.Web.Models;

public class BrandOfferForm
{
    [Required(ErrorMessage = "Enter the brand name.")]
    [StringLength(80, MinimumLength = 2)]
    [Display(Name = "Brand")]
    public string BrandName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the country.")]
    [StringLength(80, MinimumLength = 2)]
    public string Country { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a contact name.")]
    [StringLength(120, MinimumLength = 2)]
    [Display(Name = "Contact")]
    public string ContactName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter an email address.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(160)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Describe the deal in at least a short note.")]
    [StringLength(1000, MinimumLength = 10, ErrorMessage = "The note must be between 10 and 1000 characters.")]
    [Display(Name = "Note")]
    public string Note { get; set; } = string.Empty;

    public BrandOfferDraft ToDraft()
    {
        return new BrandOfferDraft
        {
            BrandName = BrandName,
            Country = Country,
            ContactName = ContactName,
            Email = Email,
            Note = Note
        };
    }
}
