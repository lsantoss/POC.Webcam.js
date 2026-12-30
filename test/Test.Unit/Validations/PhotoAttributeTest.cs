using POC.Webcam.js.Validations;

namespace POC.Webcam.js.Test.Unit.Validations;

[TestFixture]
[TestOf(typeof(PhotoAttribute))]
[Category("Unit")]
internal class PhotoAttributeTest
{
    [Test]
    [Description("Verifies that only a PNG or JPEG in base64 is valid, and that the absence of a photo is left to the required rule.")]
    [TestCaseSource(typeof(PhotoAttributeTestCaseSource), nameof(PhotoAttributeTestCaseSource.IsValid_AnyValue_ShouldReturnExpected))]
    public void IsValid_AnyValue_ShouldReturnExpected(string value, bool expectedResult)
    {
        //Act
        var result = new PhotoAttribute().IsValid(value);

        //Assert
        Assert.That(result, Is.EqualTo(expectedResult));
    }
}

//==================================================================================================================================
//========================================================= TestCaseSource =========================================================
//==================================================================================================================================

file static class PhotoAttributeTestCaseSource
{
    public static readonly object[] IsValid_AnyValue_ShouldReturnExpected =
    [
        new object[] { null, true },
        new object[] { string.Empty, true },
        new object[] { "iVBORw0KGgo=", true },
        new object[] { "/9j/4AAQ", true },
        new object[] { "iVBORw0KGgo", false },
        new object[] { "aW1hZ2U=", false },
        new object[] { "not base64", false }
    ];
}
