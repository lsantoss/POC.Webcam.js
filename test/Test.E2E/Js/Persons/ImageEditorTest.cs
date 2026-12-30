namespace POC.Webcam.js.Test.E2E.Js.Persons;

[TestFixture]
[Category("E2E")]
internal class ImageEditorTest : BrowserTest
{
    private static readonly string[] colors = ["ff0000", "00ff00", "0000ff", "808080"];

    [Test]
    [Description("Verifies that a rotation swaps the width and the height, and keeps the whole photo in any proportion.")]
    [TestCaseSource(typeof(ImageEditorTestCaseSource), nameof(ImageEditorTestCaseSource.Rotate_AnyProportion_ShouldKeepWholePhoto))]
    public async Task Rotate_AnyProportion_ShouldKeepWholePhoto(string function, int width, int height, string[] expectedColors)
    {
        //Arrange
        var photo = await CreatePhotoAsync(colors, width, height);

        //Act
        var result = await EditAsync(photo, function);

        //Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(await GetSizeAsync(result), Is.EqualTo([height, width]));
            Assert.That(await GetColorsAsync(result), Is.EqualTo(expectedColors));
            Assert.That(await CountTransparentPixelsAsync(result), Is.Zero);
        }
    }

    [Test]
    [Description("Verifies that a photo rotated four times returns to the original one, without losing any part.")]
    [TestCaseSource(typeof(ImageEditorTestCaseSource), nameof(ImageEditorTestCaseSource.Rotate_FourTimes_ShouldReturnOriginalPhoto))]
    public async Task Rotate_FourTimes_ShouldReturnOriginalPhoto(string function)
    {
        //Arrange
        var photo = await CreatePhotoAsync(colors, 60, 100);

        //Act
        var result = await EditAsync(photo, function, function, function, function);

        //Assert
        Assert.That(result, Is.EqualTo(photo));
    }

    [Test]
    [Description("Verifies that the filters keep the size of the photo.")]
    [TestCaseSource(typeof(ImageEditorTestCaseSource), nameof(ImageEditorTestCaseSource.Filter_AnyPhoto_ShouldKeepSize))]
    public async Task Filter_AnyPhoto_ShouldKeepSize(string function)
    {
        //Arrange
        var photo = await CreatePhotoAsync(colors, 60, 100);

        //Act
        var result = await EditAsync(photo, function);

        //Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(await GetSizeAsync(result), Is.EqualTo([60, 100]));
            Assert.That(result, Is.Not.EqualTo(photo));
        }
    }

    [Test]
    [Description("Verifies that an edited photo keeps its format, because a photo of a cell phone converted to PNG exceeds the limit of the server.")]
    [TestCaseSource(typeof(ImageEditorTestCaseSource), nameof(ImageEditorTestCaseSource.Edit_AnyFormat_ShouldKeepFormat))]
    public async Task Edit_AnyFormat_ShouldKeepFormat(string function, string format)
    {
        //Arrange
        var photo = await CreatePhotoAsync(colors, format: format);

        //Act
        var result = await EditAsync(photo, function);

        //Assert
        Assert.That(result, Does.StartWith($"data:{format};base64,"));
    }

    private Task<string> EditAsync(string photo, params string[] functions) => Page.EvaluateAsync<string>("""
            async ({ photo, functions }) => {
                const editor = await import("/js/persons/image-editor.js");
                for (const name of functions)
                    photo = await editor[name](photo);
                return photo;
            }
            """, new { photo, functions });

    private Task<int> CountTransparentPixelsAsync(string photo) => Page.EvaluateAsync<int>("""
            async photo => {
                const image = new Image();
                image.src = photo;
                await image.decode();
                const canvas = document.createElement("canvas");
                canvas.width = image.naturalWidth;
                canvas.height = image.naturalHeight;
                const context = canvas.getContext("2d");
                context.drawImage(image, 0, 0);
                return context.getImageData(0, 0, canvas.width, canvas.height).data.filter((value, index) => index % 4 === 3 && value !== 255).length;
            }
            """, photo);
}

//==================================================================================================================================
//========================================================= TestCaseSource =========================================================
//==================================================================================================================================

file static class ImageEditorTestCaseSource
{
    private static readonly string[] rightColors = ["0000ff", "ff0000", "808080", "00ff00"];
    private static readonly string[] leftColors = ["00ff00", "808080", "ff0000", "0000ff"];

    public static readonly object[] Rotate_AnyProportion_ShouldKeepWholePhoto =
    [
        new object[] { "rotateRight", 60, 100, rightColors },
        new object[] { "rotateRight", 100, 60, rightColors },
        new object[] { "rotateRight", 100, 100, rightColors },
        new object[] { "rotateLeft", 60, 100, leftColors },
        new object[] { "rotateLeft", 100, 60, leftColors },
        new object[] { "rotateLeft", 100, 100, leftColors }
    ];

    public static readonly object[] Rotate_FourTimes_ShouldReturnOriginalPhoto =
    [
        new object[] { "rotateRight" },
        new object[] { "rotateLeft" }
    ];

    public static readonly object[] Filter_AnyPhoto_ShouldKeepSize =
    [
        new object[] { "increaseBrightness" },
        new object[] { "decreaseBrightness" },
        new object[] { "convertToGrayscale" }
    ];

    public static readonly object[] Edit_AnyFormat_ShouldKeepFormat =
    [
        new object[] { "rotateRight", "image/jpeg" },
        new object[] { "rotateRight", "image/png" },
        new object[] { "increaseBrightness", "image/jpeg" },
        new object[] { "increaseBrightness", "image/png" }
    ];
}
