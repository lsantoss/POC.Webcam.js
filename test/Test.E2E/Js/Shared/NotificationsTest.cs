using Microsoft.Playwright;
using System.Text.RegularExpressions;
using static Microsoft.Playwright.Assertions;

namespace POC.Webcam.js.Test.E2E.Js.Shared;

[TestFixture]
[Category("E2E")]
internal class NotificationsTest : BrowserTest
{
    private ILocator Toast => Page.Locator("#toast-container .toast");

    [Test]
    [Description("Verifies that each type of message has its color, icon, role and a close button that can be seen over the color.")]
    [TestCaseSource(typeof(NotificationsTestCaseSource), nameof(NotificationsTestCaseSource.Notify_EachType_ShouldDisplayMessageWithStyle))]
    public async Task Notify_EachType_ShouldDisplayMessageWithStyle(string function, string colorClass, string icon, string role, bool hasWhiteCloseButton)
    {
        //Act
        await NotifyAsync(function, "Message");

        //Assert
        await Expect(Toast.Locator(".toast-body")).ToHaveTextAsync("Message");
        await Expect(Toast).ToContainClassAsync(colorClass);
        await Expect(Toast).ToHaveAttributeAsync("role", role);
        await Expect(Toast.Locator("use")).ToHaveAttributeAsync("href", $"/images/toast-icons.svg#{icon}");
        await Expect(Toast.Locator(".btn-close-white")).ToHaveCountAsync(hasWhiteCloseButton ? 1 : 0);
    }

    [Test]
    [Description("Verifies that the file of icons has the icon of each type of message.")]
    [TestCaseSource(typeof(NotificationsTestCaseSource), nameof(NotificationsTestCaseSource.Icons_EachType_ShouldExist))]
    public async Task Icons_EachType_ShouldExist(string icon)
    {
        //Act
        var response = await Page.APIRequest.GetAsync("/images/toast-icons.svg");

        //Assert
        Assert.That(await response.TextAsync(), Does.Contain($"<symbol id=\"{icon}\""));
    }

    [Test]
    [Description("Verifies that a message with HTML is displayed as text.")]
    public async Task Notify_MessageWithHtml_ShouldDisplayAsText()
    {
        //Act
        await NotifyAsync("notifyError", "<b>Message</b>");

        //Assert
        await Expect(Toast.Locator(".toast-body")).ToHaveTextAsync("<b>Message</b>");
        await Expect(Toast.Locator("b")).ToHaveCountAsync(0);
    }

    [Test]
    [Description("Verifies that a list of messages is displayed in one toast, each message in its own line with its icon and with a space between them.")]
    public async Task NotifyError_ManyMessages_ShouldDisplayInOneToast()
    {
        //Act
        await Page.EvaluateAsync("async () => (await import('/js/shared/notifications.js')).notifyError(['First', 'Second'])");

        //Assert
        var messages = Toast.Locator(".toast-body > div");
        await Expect(Toast).ToHaveCountAsync(1);
        await Expect(messages).ToHaveTextAsync(["First", "Second"]);
        await Expect(messages.Locator("use[href='/images/toast-icons.svg#error']")).ToHaveCountAsync(2);
        await Expect(messages.First.Locator("use")).ToHaveCountAsync(1);

        var space = await Toast.Locator(".toast-body").EvaluateAsync<double>("x => x.children[1].offsetTop - x.children[0].offsetTop - x.children[0].offsetHeight");
        Assert.That(space, Is.GreaterThan(0));
    }

    [Test]
    [Description("Verifies that a new message is displayed below the others, and that each one is closed on its own.")]
    public async Task Notify_ManyMessages_ShouldCloseOnlyClicked()
    {
        //Arrange
        await PauseClockAsync();
        await NotifyAsync("notifyInfo", "First");
        await NotifyAsync("notifyInfo", "Second");
        await Expect(Toast.Locator(".toast-body")).ToHaveTextAsync(["First", "Second"]);

        //Act
        await Toast.First.ClickAsync();
        await RunClockAsync(1000);

        //Assert
        await Expect(Toast.Locator(".toast-body")).ToHaveTextAsync(["Second"]);
    }

    [Test]
    [Description("Verifies that the message is removed by its close button.")]
    public async Task Notify_CloseButton_ShouldRemoveMessage()
    {
        //Arrange
        await NotifyAsync("notifyInfo", "Message");

        //Act
        await Button("Close").ClickAsync();

        //Assert
        await Expect(Toast).ToHaveCountAsync(0);
    }

    [Test]
    [Description("Verifies that the message is removed after 3 seconds, not before, with the progress bar using the same time.")]
    public async Task Notify_AfterDuration_ShouldRemoveMessage()
    {
        //Arrange
        await PauseClockAsync();
        await NotifyAsync("notifyInfo", "Message");
        await WaitForToastAsync();

        //Act
        await RunClockAsync(2500);
        var countBefore = await Toast.CountAsync();
        var barDuration = await GetProgressBarStyleAsync("animationDuration");
        await RunClockAsync(1500);

        //Assert
        Assert.That(countBefore, Is.EqualTo(1));
        Assert.That(barDuration, Is.EqualTo("3s"));
        await Expect(Toast).ToHaveCountAsync(0);
    }

    [Test]
    [Description("Verifies that the message and the progress bar are kept while the mouse is over them, and that the time starts again afterwards.")]
    public async Task Notify_MouseOver_ShouldKeepMessageUntilMouseLeaves()
    {
        //Arrange
        await PauseClockAsync();
        await NotifyAsync("notifyInfo", "Message");
        await WaitForToastAsync();

        //Act
        await Toast.HoverAsync();
        var barOver = await GetProgressBarStyleAsync("animationName");
        await RunClockAsync(10_000);
        var countOver = await Toast.CountAsync();

        await Page.Mouse.MoveAsync(0, 300);
        var barAfter = await GetProgressBarStyleAsync("animationName");
        await RunClockAsync(4000);

        //Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(countOver, Is.EqualTo(1));
            Assert.That(barOver, Is.EqualTo("none"));
            Assert.That(barAfter, Is.EqualTo("toast-progress"));
        }

        await Expect(Toast).ToHaveCountAsync(0);
    }

    private Task NotifyAsync(string function, string message) =>
        Page.EvaluateAsync("async ([name, message]) => (await import('/js/shared/notifications.js'))[name](message)", new[] { function, message });

    private async Task PauseClockAsync()
    {
        await Page.Clock.InstallAsync();
        await Page.ReloadAsync();
        await Page.Clock.PauseAtAsync(DateTime.UtcNow.AddMinutes(1));
    }

    private Task RunClockAsync(long milliseconds) => Page.Clock.RunForAsync(milliseconds);

    private async Task WaitForToastAsync()
    {
        await RunClockAsync(500);
        await Expect(Toast).Not.ToHaveClassAsync(new Regex("showing"));
    }

    private Task<string> GetProgressBarStyleAsync(string property) =>
        Toast.Locator(".toast-progress").EvaluateAsync<string>("(bar, property) => getComputedStyle(bar)[property]", property);
}

//==================================================================================================================================
//========================================================= TestCaseSource =========================================================
//==================================================================================================================================

file static class NotificationsTestCaseSource
{
    public static readonly object[] Notify_EachType_ShouldDisplayMessageWithStyle =
    [
        new object[] { "notifySuccess", "text-bg-success", "success", "status", true },
        new object[] { "notifyInfo", "text-bg-info", "info", "status", false },
        new object[] { "notifyError", "text-bg-danger", "error", "alert", true }
    ];

    public static readonly object[] Icons_EachType_ShouldExist =
    [
        new object[] { "success" },
        new object[] { "info" },
        new object[] { "error" }
    ];
}
