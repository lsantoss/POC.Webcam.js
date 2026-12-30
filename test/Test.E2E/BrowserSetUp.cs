using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Playwright;

namespace POC.Webcam.js.Test.E2E;

[SetUpFixture]
internal class BrowserSetUp
{
    private static WebApplicationFactory<Program> _factory;
    private static IPlaywright _playwright;

    public static IBrowser Browser { get; private set; }

    public static string BaseUrl => _factory.ClientOptions.BaseAddress.ToString();

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _factory = new WebApplicationFactory<Program>();
        _factory.UseKestrel(0);
        _factory.StartServer();

        _playwright = await Playwright.CreateAsync();
        Browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Args = ["--use-fake-device-for-media-stream", "--use-fake-ui-for-media-stream"]
        });
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        if (Browser != null)
            await Browser.DisposeAsync();

        _playwright?.Dispose();

        if (_factory != null)
            await _factory.DisposeAsync();
    }
}
