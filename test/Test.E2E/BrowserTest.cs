using Microsoft.Playwright;
using System.Text.RegularExpressions;

namespace POC.Webcam.js.Test.E2E;

internal abstract class BrowserTest
{
    protected List<string> PageErrors { get; } = [];

    protected IPage Page { get; private set; }

    [SetUp]
    public async Task SetUp()
    {
        PageErrors.Clear();
        Page = await BrowserSetUp.Browser.NewPageAsync(new BrowserNewPageOptions { BaseURL = BrowserSetUp.BaseUrl });
        Page.SetDefaultTimeout(10_000);
        Page.PageError += (_, error) => PageErrors.Add(error);

        await DeletePersonsAsync();
        await CreatePersonAsync("Existing");
        await Page.GotoAsync("/");
    }

    [TearDown]
    public async Task TearDown()
    {
        await Page.CloseAsync();
        Assert.That(PageErrors, Is.Empty, "JavaScript errors in the page");
    }

    protected ILocator Button(string name) => Page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = name, Exact = true });

    protected ILocator Link(string name) => Page.GetByRole(AriaRole.Link, new PageGetByRoleOptions { Name = name, Exact = true });

    protected Task CreatePersonAsync(string name)
    {
        return PostAsync("/Person/Create", new Dictionary<string, string>
        {
            ["Name"] = name,
            ["Birth"] = "1990-05-20",
            ["Email"] = "existing@test.com",
            ["Phone"] = "(32) 3222-5555",
            ["Image"] = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg=="
        });
    }

    protected static int[] ToChannels(string[] colors) => [.. colors.SelectMany(Convert.FromHexString).Select(x => (int)x)];

    protected Task<string> CreatePhotoAsync(string[] colors, int width = 100, int height = 100, string format = "image/png") => Page.EvaluateAsync<string>("""
            ({ colors, width, height, format }) => {
                const canvas = document.createElement("canvas");
                canvas.width = width;
                canvas.height = height;
                const context = canvas.getContext("2d");
                colors.forEach((color, index) => {
                    context.fillStyle = `#${color}`;
                    context.fillRect(index % 2 * width / 2, Math.floor(index / 2) * height / 2, width / 2, height / 2);
                });
                return canvas.toDataURL(format);
            }
            """, new { colors, width, height, format });

    protected Task<int[]> GetSizeAsync(string photo) => Page.EvaluateAsync<int[]>("""
            async photo => {
                const image = new Image();
                image.src = photo;
                await image.decode();
                return [image.naturalWidth, image.naturalHeight];
            }
            """, photo);

    protected Task<string[]> GetColorsAsync(string photo) => Page.EvaluateAsync<string[]>("""
            async photo => {
                const image = new Image();
                image.src = photo;
                await image.decode();
                const canvas = document.createElement("canvas");
                canvas.width = image.naturalWidth;
                canvas.height = image.naturalHeight;
                const context = canvas.getContext("2d");
                context.drawImage(image, 0, 0);
                return [[1, 1], [3, 1], [1, 3], [3, 3]].map(([x, y]) =>
                    [...context.getImageData(canvas.width * x / 4, canvas.height * y / 4, 1, 1).data].slice(0, 3).map(value => value.toString(16).padStart(2, "0")).join(""));
            }
            """, photo);

    protected async Task DeletePersonsAsync()
    {
        var html = await GetAsync("/");

        foreach (Match match in Regex.Matches(html, "/Person/Delete/[0-9]+"))
            await PostAsync(match.Value, []);
    }

    private async Task<string> GetAsync(string url)
    {
        var response = await Page.APIRequest.GetAsync(url);
        return await response.TextAsync();
    }

    private async Task PostAsync(string url, Dictionary<string, string> fields)
    {
        var html = await GetAsync("/Person/Create");
        var form = Page.APIRequest.CreateFormData();
        form.Append("__RequestVerificationToken", Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]* value=\"([^\"]+)\"").Groups[1].Value);

        foreach (var (field, value) in fields)
            form.Append(field, value);

        var response = await Page.APIRequest.PostAsync(url, new APIRequestContextOptions { Multipart = form });
        Assert.That(response.Ok, Is.True, $"The data of the test was not prepared: {url}");
    }
}
