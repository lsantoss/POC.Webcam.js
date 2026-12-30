using POC.Webcam.js.Validations;
using System.ComponentModel.DataAnnotations;

namespace POC.Webcam.js.Models.Person;

public class PersonViewModel
{
    private const string AreaCodes = "1[1-9]|2[12478]|3[1-578]|4[1-9]|5[1345]|6[1-9]|7[134579]|8[1-9]|9[1-9]";

    [Display(Name = "Id", Prompt = "Enter the id")]
    [Required(ErrorMessage = "The Id field is required")]
    [Range(0, long.MaxValue, ErrorMessage = "The Id field must be greater than or equal to 0 and less than 9223372036854775807.")]
    public long Id { get; set; }

    [Display(Name = "Name", Prompt = "Enter the name")]
    [Required(ErrorMessage = "The Name field is required")]
    [StringLength(maximumLength: 50, MinimumLength = 2, ErrorMessage = "The Name field must have between 2 and 50 characters.")]
    public string Name { get; set; }

    [Display(Name = "Birth", Prompt = "Enter the birth")]
    [Required(ErrorMessage = "The Birth field is required")]
    [DataType(DataType.Date, ErrorMessage = "The Date of Birth field is not a valid date.")]
    [BirthDate(ErrorMessage = "The Birth field must be between 01/01/1900 and today.")]
    [DisplayFormat(DataFormatString = "{0:dd'/'MM'/'yyyy}")]
    public DateTime? Birth { get; set; }

    [Display(Name = "Email", Prompt = "Enter the email")]
    [Required(ErrorMessage = "The Email field is required")]
    [EmailAddress(ErrorMessage = "Invalid format for the email entered.")]
    [RegularExpression(@"[^@\s]+@[^@\s.]+(\.[^@\s.]+)+", ErrorMessage = "Invalid format for the email entered.")]
    [StringLength(50, ErrorMessage = "The Email field cannot exceed 50 characters.")]
    public string Email { get; set; }

    [Display(Name = "Phone", Prompt = "(32) 93222-5555")]
    [Required(ErrorMessage = "The Phone field is required")]
    [RegularExpression(@"\((" + AreaCodes + @")\) (9[0-9]{4}|[2-5][0-9]{3})-[0-9]{4}", ErrorMessage = "The Phone field must have a valid area code, such as (32) 3222-5555 or (32) 93222-5555.")]
    public string Phone { get; set; }

    [Display(Name = "Image", Prompt = "Take or choose a photo")]
    [Required(ErrorMessage = "The Image field is required")]
    [Photo(ErrorMessage = "The Image field is not a valid image.")]
    [StringLength(20 * 1024 * 1024, ErrorMessage = "The photo cannot exceed 15 MB.")]
    public string Image { get; set; }
}
