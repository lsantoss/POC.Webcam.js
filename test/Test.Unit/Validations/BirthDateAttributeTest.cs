using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using POC.Webcam.js.Validations;

namespace POC.Webcam.js.Test.Unit.Validations;

[TestFixture]
[TestOf(typeof(BirthDateAttribute))]
[Category("Unit")]
internal class BirthDateAttributeTest
{
    [Test]
    [Description("Verifies that only a date from 01/01/1900 to today is valid, and that the absence of a date is left to the required rule.")]
    [TestCaseSource(typeof(BirthDateAttributeTestCaseSource), nameof(BirthDateAttributeTestCaseSource.IsValid_AnyValue_ShouldReturnExpected))]
    public void IsValid_AnyValue_ShouldReturnExpected(object value, bool expectedResult)
    {
        //Act
        var result = new BirthDateAttribute().IsValid(value);

        //Assert
        Assert.That(result, Is.EqualTo(expectedResult));
    }

    [Test]
    [Description("Verifies that the field of the page receives the limits and the message of each one.")]
    public void AddValidation_AnyField_ShouldAddLimitsAndMessages()
    {
        //Arrange
        var attributes = new Dictionary<string, string>();
        var provider = new EmptyModelMetadataProvider();
        var context = new ClientModelValidationContext(new ActionContext(), provider.GetMetadataForType(typeof(DateTime)), provider, attributes);

        //Act
        new BirthDateAttribute { ErrorMessage = "Message" }.AddValidation(context);

        //Assert
        Assert.That(attributes, Is.EquivalentTo(new Dictionary<string, string>
        {
            ["min"] = "1900-01-01",
            ["max"] = $"{DateTime.Today:yyyy-MM-dd}",
            ["data-msg-min"] = "Message",
            ["data-msg-max"] = "Message"
        }));
    }
}

//==================================================================================================================================
//========================================================= TestCaseSource =========================================================
//==================================================================================================================================

file static class BirthDateAttributeTestCaseSource
{
    public static readonly object[] IsValid_AnyValue_ShouldReturnExpected =
    [
        new object[] { null, true },
        new object[] { new DateTime(1899, 12, 31), false },
        new object[] { new DateTime(1900, 1, 1), true },
        new object[] { new DateTime(1990, 5, 20), true },
        new object[] { DateTime.Today, true },
        new object[] { DateTime.Today.AddDays(1).AddSeconds(-1), true },
        new object[] { DateTime.Today.AddDays(1), false }
    ];
}
