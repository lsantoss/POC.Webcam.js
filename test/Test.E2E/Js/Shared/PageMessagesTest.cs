using static Microsoft.Playwright.Assertions;

namespace POC.Webcam.js.Test.E2E.Js.Shared;

[TestFixture]
[Category("E2E")]
internal class PageMessagesTest : BrowserTest
{
    [Test]
    [Description("Verifies that each message sent by the server is displayed with its type, and that the empty ones are ignored.")]
    [TestCaseSource(typeof(PageMessagesTestCaseSource), nameof(PageMessagesTestCaseSource.Load_ServerMessage_ShouldDisplayWithType))]
    public async Task Load_ServerMessage_ShouldDisplayWithType(string field, string expectedClass)
    {
        //Arrange
        await Page.EvaluateAsync("field => document.getElementById(field).value = 'Message'", field);

        //Act
        await Page.EvaluateAsync("() => import('/js/shared/page-messages.js?again')");

        //Assert
        var toast = Page.Locator("#toast-container .toast");
        await Expect(toast).ToHaveCountAsync(1);
        await Expect(toast).ToContainClassAsync(expectedClass);
        await Expect(toast.Locator(".toast-body")).ToHaveTextAsync("Message");
    }
}

//==================================================================================================================================
//========================================================= TestCaseSource =========================================================
//==================================================================================================================================

file static class PageMessagesTestCaseSource
{
    public static readonly object[] Load_ServerMessage_ShouldDisplayWithType =
    [
        new object[] { "toast-success", "text-bg-success" },
        new object[] { "toast-info", "text-bg-info" },
        new object[] { "toast-error", "text-bg-danger" }
    ];
}
