using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace POC.Webcam.js.Test.E2E.Js.Persons;

[TestFixture]
[Category("E2E")]
internal class PhoneMaskTest : BrowserTest
{
    private ILocator Phone => Page.Locator("#Phone");

    [SetUp]
    public Task OpenFormAsync() => Page.GotoAsync("/Person/Create");

    [Test]
    [Description("Verifies that the phone is formatted while it is typed, ignoring what is not a digit and the digits in excess.")]
    [TestCaseSource(typeof(PhoneMaskTestCaseSource), nameof(PhoneMaskTestCaseSource.Type_AnyText_ShouldFormat))]
    public async Task Type_AnyText_ShouldFormat(string text, string expectedPhone)
    {
        //Act
        await Phone.PressSequentiallyAsync(text);

        //Assert
        await Expect(Phone).ToHaveValueAsync(expectedPhone);
    }

    [Test]
    [Description("Verifies that a pasted phone is formatted, and that one with too many digits is kept to be corrected, instead of becoming another phone.")]
    [TestCaseSource(typeof(PhoneMaskTestCaseSource), nameof(PhoneMaskTestCaseSource.Paste_AnyText_ShouldFormatOnlyPhone))]
    public async Task Paste_AnyText_ShouldFormatOnlyPhone(string text, string expectedPhone)
    {
        //Arrange
        await Page.Locator("#Name").FillAsync(text);
        await Page.Locator("#Name").PressAsync("Control+A");
        await Page.Keyboard.PressAsync("Control+C");

        //Act
        await Phone.PressAsync("Control+V");

        //Assert
        await Expect(Phone).ToHaveValueAsync(expectedPhone);
    }

    [Test]
    [Description("Verifies that the cursor stays where the phone is corrected, and that the separators do not block it.")]
    [TestCaseSource(typeof(PhoneMaskTestCaseSource), nameof(PhoneMaskTestCaseSource.Edit_MiddleOfPhone_ShouldKeepCursor))]
    public async Task Edit_MiddleOfPhone_ShouldKeepCursor(int position, string[] keys, string expectedPhone, int expectedPosition)
    {
        //Arrange
        await Phone.PressSequentiallyAsync("3232225555");
        await Phone.EvaluateAsync("(field, position) => field.setSelectionRange(position, position)", position);

        //Act
        foreach (var key in keys)
            await Page.Keyboard.PressAsync(key);

        //Assert
        await Expect(Phone).ToHaveValueAsync(expectedPhone);
        Assert.That(await Phone.EvaluateAsync<int>("field => field.selectionStart"), Is.EqualTo(expectedPosition));
    }

    [Test]
    [Description("Verifies that the whole phone can be deleted from the end, one digit at a time.")]
    public async Task Backspace_WholePhone_ShouldClearField()
    {
        //Arrange
        await Phone.PressSequentiallyAsync("32932225555");

        //Act
        for (var i = 0; i < 11; i++)
            await Phone.PressAsync("Backspace");

        //Assert
        await Expect(Phone).ToHaveValueAsync("");
    }
}

//==================================================================================================================================
//========================================================= TestCaseSource =========================================================
//==================================================================================================================================

file static class PhoneMaskTestCaseSource
{
    public static readonly object[] Type_AnyText_ShouldFormat =
    [
        new object[] { "3", "(3" },
        new object[] { "32", "(32" },
        new object[] { "323", "(32) 3" },
        new object[] { "323222", "(32) 3222" },
        new object[] { "3232225", "(32) 3222-5" },
        new object[] { "3232225555", "(32) 3222-5555" },
        new object[] { "3293222", "(32) 93222" },
        new object[] { "32932225555", "(32) 93222-5555" },
        new object[] { "(32) 93222-5555", "(32) 93222-5555" },
        new object[] { "32322255557", "(32) 3222-5555" },
        new object[] { "559322255557", "(55) 93222-5555" },
        new object[] { "abc", "" },
        new object[] { "3a2b3", "(32) 3" }
    ];

    public static readonly object[] Paste_AnyText_ShouldFormatOnlyPhone =
    [
        new object[] { "32932225555", "(32) 93222-5555" },
        new object[] { "32 3222.5555", "(32) 3222-5555" },
        new object[] { "+55 (32) 93222-5555", "(32) 93222-5555" },
        new object[] { "5532932225555", "5532932225555" },
        new object[] { "553232225555", "553232225555" }
    ];

    public static readonly object[] Edit_MiddleOfPhone_ShouldKeepCursor =
    [
        new object[] { 7, new[] { "Backspace" }, "(32) 3225-555", 6 },
        new object[] { 7, new[] { "Backspace", "4" }, "(32) 3422-5555", 7 },
        new object[] { 10, new[] { "Backspace", "Backspace" }, "(32) 3225-555", 8 },
        new object[] { 9, new[] { "Delete", "Delete" }, "(32) 3222-555", 10 }
    ];
}
