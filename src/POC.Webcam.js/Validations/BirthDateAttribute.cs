using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;

namespace POC.Webcam.js.Validations;

[AttributeUsage(AttributeTargets.Property)]
public sealed class BirthDateAttribute : ValidationAttribute, IClientModelValidator
{
    private static readonly DateTime _minimum = new(1900, 1, 1);

    public override bool IsValid(object value) => value is not DateTime date || (date >= _minimum && date.Date <= DateTime.Today);

    public void AddValidation(ClientModelValidationContext context)
    {
        // jquery-validation reads the limits from min and max, which also limit the calendar of the browser.
        context.Attributes["min"] = _minimum.ToString("yyyy'-'MM'-'dd");
        context.Attributes["max"] = DateTime.Today.ToString("yyyy'-'MM'-'dd");
        context.Attributes["data-msg-min"] = ErrorMessage;
        context.Attributes["data-msg-max"] = ErrorMessage;
    }
}
