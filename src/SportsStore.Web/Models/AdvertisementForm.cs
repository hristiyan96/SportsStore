using System.ComponentModel.DataAnnotations;
using SportsStore.Services.Advertising;

namespace SportsStore.Web.Models;

public class AdvertisementForm
{
    [Required(ErrorMessage = "Enter a title.")]
    [StringLength(80, MinimumLength = 2)]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the message.")]
    [StringLength(240, MinimumLength = 10, ErrorMessage = "The message must be between 10 and 240 characters.")]
    public string Message { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a path inside the shop, such as /Catalog.")]
    [StringLength(200)]
    [Display(Name = "Shop path")]
    public string TargetPath { get; set; } = "/Catalog";

    public AdvertisementDraft ToDraft()
    {
        return new AdvertisementDraft
        {
            Title = Title,
            Message = Message,
            TargetPath = TargetPath
        };
    }
}
