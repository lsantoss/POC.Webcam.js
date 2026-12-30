using Microsoft.Playwright;
using System.Text;
using System.Text.RegularExpressions;
using static Microsoft.Playwright.Assertions;

namespace POC.Webcam.js.Test.E2E.Person;

[TestFixture]
[Category("E2E")]
internal class PersonPageTest : BrowserTest
{
    private const string red = "ff0000";
    private const string green = "00ff00";
    private const string blue = "0000ff";
    private const string gray = "808080";

    [Test]
    [Description("Verifies that a person with a photo of the webcam is inserted and displayed in the list, with the photo.")]
    public async Task Create_WebcamPhoto_ShouldDisplayInList()
    {
        //Arrange
        await OpenCreateAsync();
        await TakePictureAsync();
        await ConfirmPhotoAsync();
        await Expect(FinalPhoto).ToBeVisibleAsync();
        var photo = await PhotoField.InputValueAsync();
        await FillFormAsync("Ana");

        //Act
        await Button("Insert").ClickAsync();

        //Assert
        await ExpectMessageAsync("Person added successfully!");
        await Expect(Rows).ToHaveCountAsync(2);
        await Expect(Rows.Nth(1)).ToContainTextAsync("Ana");
        await Expect(Rows.Nth(1)).ToContainTextAsync("ana@test.com");
        await Expect(Rows.Nth(1)).ToContainTextAsync("(32) 93222-5555");

        var listPhoto = Rows.Nth(1).Locator("img");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(await GetBase64Async(listPhoto), Is.EqualTo(photo));
            Assert.That(await listPhoto.EvaluateAsync<int[]>("x => [x.naturalWidth, x.naturalHeight]"), Is.EqualTo([225, 225]));
        }
    }

    [Test]
    [Description("Verifies that a person with a photo of the device is inserted and displayed in the list, with the photo.")]
    public async Task Create_LocalPhoto_ShouldDisplayInList()
    {
        //Arrange
        await OpenCreateAsync();
        await ChooseFileAsync(red, green, blue, gray);
        await ConfirmPhotoAsync();
        var photo = await PhotoField.InputValueAsync();
        await FillFormAsync("Ana");

        //Act
        await Button("Insert").ClickAsync();

        //Assert
        await ExpectMessageAsync("Person added successfully!");
        await Expect(Rows).ToHaveCountAsync(2);
        Assert.That(await GetBase64Async(Rows.Nth(1).Locator("img")), Is.EqualTo(photo));
    }

    [Test]
    [Description("Verifies that the form without any value displays the message of each field in one toast, marks the fields, does not move the page and is not sent.")]
    public async Task Create_WithoutFields_ShouldDisplayMessages()
    {
        //Arrange
        await OpenCreateAsync();
        await WaitForWebcamAsync();
        var positions = await GetPositionsAsync();

        //Act
        await Button("Insert").ClickAsync();

        //Assert
        await Expect(ValidationMessages).ToHaveTextAsync(
        [
            "The Name field is required",
            "The Birth field is required",
            "The Email field is required",
            "The Phone field is required",
            "The Image field is required"
        ]);
        await Expect(InvalidFields).ToHaveCountAsync(5);
        Assert.That(await GetPositionsAsync(), Is.EqualTo(positions));
        await Expect(Page).ToHaveURLAsync(new Regex("/Person/Create$"));
    }

    [Test]
    [Description("Verifies that an invalid value displays the message of its field and is not sent.")]
    [TestCaseSource(typeof(PersonPageTestCaseSource), nameof(PersonPageTestCaseSource.Create_InvalidField_ShouldDisplayMessage))]
    public async Task Create_InvalidField_ShouldDisplayMessage(string field, string value, string expectedMessage)
    {
        //Arrange
        await OpenCreateAsync();
        await ChooseFileAsync(red, green, blue, gray);
        await ConfirmPhotoAsync();
        await FillFormAsync("Ana");
        await Page.Locator(field).FillAsync(value);
        await Page.EvaluateAsync("() => window.isSamePage = true");

        //Act
        await Button("Insert").ClickAsync();

        //Assert
        await Expect(ValidationMessages).ToHaveTextAsync([expectedMessage]);
        await Expect(InvalidFields).ToHaveCountAsync(1);
        await Expect(Page.Locator(field)).ToHaveCSSAsync("border-top-color", "rgb(220, 53, 69)");
        Assert.That(await Page.EvaluateAsync<bool>("() => window.isSamePage === true"), Is.True);
    }

    [Test]
    [Description("Verifies that the form rejected only by the server keeps the data and the photo, and can be corrected and sent again.")]
    public async Task Create_RejectedByServer_ShouldKeepDataAndPhoto()
    {
        //Arrange
        await OpenCreateAsync();
        await TakePictureAsync();
        await ConfirmPhotoAsync();
        var photo = await PhotoField.InputValueAsync();
        await FillFormAsync("");
        var positions = await GetPositionsAsync();

        //Act
        await Page.Locator("form").EvaluateAsync("x => x.submit()");

        //Assert
        await Expect(ValidationMessages).ToHaveTextAsync(["The Name field is required"]);
        await Expect(InvalidFields).ToHaveCountAsync(1);
        await WaitForWebcamAsync();
        await Expect(Page.Locator("#Birth")).ToHaveValueAsync("2000-01-02");
        await Expect(Page.Locator("#Email")).ToHaveValueAsync("ana@test.com");
        await Expect(Page.Locator("#Phone")).ToHaveValueAsync("(32) 93222-5555");
        await Expect(PhotoField).ToHaveValueAsync(photo);
        Assert.That(await GetBase64Async(FinalPhoto), Is.EqualTo(photo));
        Assert.That(await GetPositionsAsync(), Is.EqualTo(positions));

        await FillFormAsync("Ana");
        await Button("Insert").ClickAsync();
        await ExpectMessageAsync("Person added successfully!");
    }

    [Test]
    [Description("Verifies that the form sent again while the messages are displayed replaces them, without accumulating toasts.")]
    public async Task Create_InvalidTwice_ShouldReplaceMessages()
    {
        //Arrange
        await OpenCreateAsync();
        await Button("Insert").ClickAsync();
        await Expect(ValidationMessages).ToHaveCountAsync(5);
        await Page.Locator("#Name").FillAsync("Ana");

        //Act
        await Button("Insert").ClickAsync();

        //Assert
        await Expect(ValidationMessages).ToHaveTextAsync(
        [
            "The Birth field is required",
            "The Email field is required",
            "The Phone field is required",
            "The Image field is required"
        ], new LocatorAssertionsToHaveTextOptions { Timeout = 1500 });
    }

    [Test]
    [Description("Verifies that the image field is no longer marked as invalid when a photo is chosen.")]
    public async Task Create_PhotoAfterError_ShouldUnmarkImage()
    {
        //Arrange
        await OpenCreateAsync();
        await Button("Insert").ClickAsync();
        await Expect(PhotoField).ToContainClassAsync("input-validation-error");

        //Act
        await ChooseFileAsync(red, green, blue, gray);
        await ConfirmPhotoAsync();

        //Assert
        await Expect(PhotoField).Not.ToContainClassAsync("input-validation-error");
        await Expect(InvalidFields).ToHaveCountAsync(4);
    }

    [Test]
    [Description("Verifies that the field of the photo, filled in by the page, cannot be selected with the mouse or the keyboard.")]
    public async Task Create_PhotoField_ShouldNotBeSelected()
    {
        //Arrange
        await OpenCreateAsync();

        //Act
        await ClickPositionAsync(PhotoField);
        var isFocusedByField = await IsFocusedAsync(PhotoField);
        await ClickPositionAsync(Page.Locator("label[for=Image]"));
        var isFocusedByLabel = await IsFocusedAsync(PhotoField);
        await Page.Locator("#Phone").FocusAsync();
        await Page.Keyboard.PressAsync("Tab");

        //Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(isFocusedByField, Is.False);
            Assert.That(isFocusedByLabel, Is.False);
        }

        await Expect(WebcamOption).ToBeFocusedAsync();
    }

    [Test]
    [Description("Verifies that a name with HTML is displayed as text, without being interpreted by the page.")]
    public async Task Create_NameWithHtml_ShouldDisplayAsText()
    {
        //Arrange
        const string name = "<b id='injected'>Ana</b>";
        await OpenCreateAsync();
        await ChooseFileAsync(red, green, blue, gray);
        await ConfirmPhotoAsync();
        await FillFormAsync(name);

        //Act
        await Button("Insert").ClickAsync();

        //Assert
        await Expect(Rows).ToHaveCountAsync(2);
        await Expect(Rows.Nth(1)).ToContainTextAsync(name);
        await Expect(Page.Locator("#injected")).ToHaveCountAsync(0);
    }

    [Test]
    [Description("Verifies that the back button of the create form returns to the list without inserting a person.")]
    public async Task Create_Back_ShouldReturnToList()
    {
        //Arrange
        await OpenCreateAsync();

        //Act
        await Link("Back to List").ClickAsync();

        //Assert
        await Expect(Rows).ToHaveCountAsync(1);
        await Expect(Rows.First).ToContainTextAsync("Existing");
    }

    [Test]
    [Description("Verifies that each edit of a square photo changes the expected pixels, and that the result is the photo of the form.")]
    [TestCaseSource(typeof(PersonPageTestCaseSource), nameof(PersonPageTestCaseSource.EditPhoto_OneEdit_ShouldChangePixels))]
    public async Task EditPhoto_OneEdit_ShouldChangePixels(string[] colors, string edit, string[] expectedColors)
    {
        //Arrange
        await OpenCreateAsync();
        await ChooseFileAsync(colors);

        //Act
        await EditPhotoAsync(edit);

        //Assert
        await ConfirmPhotoAsync();
        Assert.That(ToChannels(await GetFormColorsAsync()), Is.EqualTo(ToChannels(expectedColors)).Within(2));
    }

    [Test]
    [Description("Verifies that each edit starts from the result of the previous one.")]
    public async Task EditPhoto_ManyEdits_ShouldAccumulate()
    {
        //Arrange
        await OpenCreateAsync();
        await ChooseFileAsync(red, green, blue, gray);

        //Act
        await EditPhotoAsync("Rotate right");
        await EditPhotoAsync("Rotate right");

        //Assert
        await ConfirmPhotoAsync();
        Assert.That(await GetFormColorsAsync(), Is.EqualTo([gray, blue, green, red]));
    }

    [Test]
    [Description("Verifies that undo returns to the original photo, no matter how many edits were made.")]
    public async Task EditPhoto_Undo_ShouldRestoreOriginalPhoto()
    {
        //Arrange
        await OpenCreateAsync();
        await ChooseFileAsync(red, green, blue, gray);
        await EditPhotoAsync("Rotate right");
        await EditPhotoAsync("Black and white");

        //Act
        await EditPhotoAsync("Undo changes");

        //Assert
        await ConfirmPhotoAsync();
        Assert.That(await GetFormColorsAsync(), Is.EqualTo([red, green, blue, gray]));
    }

    [Test]
    [Description("Verifies that a photo canceled in the edit window is not used in the form.")]
    public async Task EditPhoto_Cancel_ShouldNotFillForm()
    {
        //Arrange
        await OpenCreateAsync();
        await TakePictureAsync();

        //Act
        await Button("Cancel").ClickAsync();

        //Assert
        await Expect(EditWindow).ToBeHiddenAsync();
        await Expect(PhotoField).ToHaveValueAsync("");
        await Expect(FinalPhoto).ToBeHiddenAsync();
    }

    [Test]
    [Description("Verifies that edits clicked before the previous one ends are all applied, even in a large photo.")]
    public async Task EditPhoto_FastClicks_ShouldApplyAll()
    {
        //Arrange
        await OpenCreateAsync();
        var photo = await CreatePhotoAsync(["000000", "404040", "808080", "ffffff"], 1500, 1500);
        await LocalPhotoOption.CheckAsync();
        await SetFileAsync("photo.png", "image/png", Convert.FromBase64String(photo.Split(',')[1]));
        await ExpectEditWindowAsync();

        //Act
        await Button("Increase brightness").EvaluateAsync("button => { button.click(); button.click(); button.click(); }");
        await ConfirmPhotoAsync();

        //Assert
        Assert.That(ToChannels(await GetFormColorsAsync()), Is.EqualTo(ToChannels(["000000", "4a4a4a", "949494", "ffffff"])).Within(3));
    }

    [Test]
    [Description("Verifies that the edit window closed with the keyboard does not use the photo, and that another one can be edited afterwards.")]
    public async Task EditPhoto_Escape_ShouldNotFillForm()
    {
        //Arrange
        await OpenCreateAsync();
        await TakePictureAsync();

        //Act
        await Page.Keyboard.PressAsync("Escape");

        //Assert
        await Expect(EditWindow).ToBeHiddenAsync();
        await Expect(PhotoField).ToHaveValueAsync("");

        await TakePictureAsync();
        await ConfirmPhotoAsync();
    }

    [Test]
    [Description("Verifies that a file that is not a photo displays a message and keeps the current photo.")]
    [TestCaseSource(typeof(PersonPageTestCaseSource), nameof(PersonPageTestCaseSource.ChooseFile_InvalidFile_ShouldDisplayMessage))]
    public async Task ChooseFile_InvalidFile_ShouldDisplayMessage(string name, string mimeType, string content)
    {
        //Arrange
        await OpenCreateAsync();
        await ChooseFileAsync(red, green, blue, gray);
        await ConfirmPhotoAsync();
        var photo = await PhotoField.InputValueAsync();

        //Act
        await SetFileAsync(name, mimeType, Encoding.UTF8.GetBytes(content));

        //Assert
        await ExpectMessageAsync("The file is not a valid PNG or JPEG image.");
        await Expect(EditWindow).ToBeHiddenAsync();
        await Expect(PhotoField).ToHaveValueAsync(photo);
    }

    [Test]
    [Description("Verifies that a photo of another format is refused before the edit window, even with the name and type of a PNG.")]
    [TestCaseSource(typeof(PersonPageTestCaseSource), nameof(PersonPageTestCaseSource.ChooseFile_OtherFormat_ShouldDisplayMessage))]
    public async Task ChooseFile_OtherFormat_ShouldDisplayMessage(string name, string mimeType)
    {
        //Arrange
        await OpenCreateAsync();
        var photo = await CreatePhotoAsync([red, green, blue, gray], format: "image/webp");
        await LocalPhotoOption.CheckAsync();

        //Act
        await SetFileAsync(name, mimeType, Convert.FromBase64String(photo.Split(',')[1]));

        //Assert
        Assert.That(photo, Does.StartWith("data:image/webp"));
        await ExpectMessageAsync("The file is not a valid PNG or JPEG image.");
        await Expect(EditWindow).ToBeHiddenAsync();
        await Expect(PhotoField).ToHaveValueAsync("");
    }

    [Test]
    [Description("Verifies that only PNG and JPEG are offered to choose, and that a person is inserted with a photo of each one.")]
    [TestCaseSource(typeof(PersonPageTestCaseSource), nameof(PersonPageTestCaseSource.ChooseFile_AllowedFormat_ShouldInsertPerson))]
    public async Task ChooseFile_AllowedFormat_ShouldInsertPerson(string name, string mimeType)
    {
        //Arrange
        await OpenCreateAsync();
        var photo = await CreatePhotoAsync([red, green, blue, gray], format: mimeType);
        await LocalPhotoOption.CheckAsync();
        await SetFileAsync(name, mimeType, Convert.FromBase64String(photo.Split(',')[1]));
        await ExpectEditWindowAsync();
        await ConfirmPhotoAsync();
        await FillFormAsync("Ana");
        await Expect(FileInput).ToHaveAttributeAsync("accept", "image/png,image/jpeg");

        //Act
        await Button("Insert").ClickAsync();

        //Assert
        await ExpectMessageAsync("Person added successfully!");
        Assert.That(await GetBase64Async(Rows.Nth(1).Locator("img")), Is.EqualTo(photo.Split(',')[1]));
    }

    [Test]
    [Description("Verifies that the chosen file is released, because the browser does not inform when the same file is chosen again.")]
    public async Task ChooseFile_Canceled_ShouldAllowSameFile()
    {
        //Arrange
        await OpenCreateAsync();
        await ChooseFileAsync(red, green, blue, gray);

        //Act
        await Button("Cancel").ClickAsync();

        //Assert
        await Expect(EditWindow).ToBeHiddenAsync();
        await Expect(FileInput).ToHaveValueAsync("");
    }

    [Test]
    [Description("Verifies that a new picture replaces the previous one.")]
    public async Task TakePicture_Again_ShouldReplacePhoto()
    {
        //Arrange
        await OpenCreateAsync();
        await TakePictureAsync();
        await ConfirmPhotoAsync();
        var firstPhoto = await PhotoField.InputValueAsync();

        //Act
        await TakePictureAsync();
        await EditPhotoAsync("Rotate right");
        await ConfirmPhotoAsync();

        //Assert
        var photo = await PhotoField.InputValueAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(photo, Is.Not.EqualTo(firstPhoto));
            Assert.That(await GetBase64Async(FinalPhoto), Is.EqualTo(photo));
        }
    }

    [Test]
    [Description("Verifies that the photo is the center of the webcam image, without being squeezed, for each proportion of the webcam.")]
    [TestCaseSource(typeof(PersonPageTestCaseSource), nameof(PersonPageTestCaseSource.TakePicture_WebcamProportion_ShouldCropCenter))]
    public async Task TakePicture_WebcamProportion_ShouldCropCenter(int width, int height)
    {
        //Arrange
        await Page.AddInitScriptAsync($$"""
            navigator.mediaDevices.getUserMedia = async () => {
                const canvas = document.createElement("canvas");
                canvas.width = {{width}};
                canvas.height = {{height}};
                const size = Math.min(canvas.width, canvas.height);
                const context = canvas.getContext("2d");
                const draw = () => {
                    context.fillStyle = "#ff0000";
                    context.fillRect(0, 0, canvas.width, canvas.height);
                    context.fillStyle = "#0000ff";
                    context.fillRect((canvas.width - size) / 2, (canvas.height - size) / 2, size, size);
                };
                draw();
                setInterval(draw, 50);
                return canvas.captureStream();
            };
            """);
        await OpenCreateAsync();

        //Act
        await TakePictureAsync();

        //Assert
        var photo = await EditedPhoto.GetAttributeAsync("src");
        var edges = await Page.EvaluateAsync<int[][]>("""
            async photo => {
                const image = new Image();
                image.src = photo;
                await image.decode();
                const canvas = document.createElement("canvas");
                canvas.width = image.naturalWidth;
                canvas.height = image.naturalHeight;
                const context = canvas.getContext("2d");
                context.drawImage(image, 0, 0);
                return [[5, 5], [219, 5], [5, 219], [219, 219]].map(([x, y]) => [...context.getImageData(x, y, 1, 1).data].slice(0, 3));
            }
            """, photo);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await GetSizeAsync(photo), Is.EqualTo([225, 225]));
            Assert.That(edges, Is.All.EqualTo(new[] { 0, 0, 255 }).Within(10));
        }

        await Expect(Page.Locator("#divWebcam video")).ToHaveCSSAsync("object-fit", "cover");
    }

    [Test]
    [Description("Verifies that a second click is ignored while the first picture is being edited.")]
    public async Task TakePicture_ClickedTwice_ShouldTakeOnePicture()
    {
        //Arrange
        await OpenCreateAsync();
        await WaitForWebcamAsync();
        await Page.EvaluateAsync("""
            () => {
                const snap = Webcam.snap;
                window.pictures = 0;
                Webcam.snap = function (callback) {
                    window.pictures++;
                    return snap.call(this, callback);
                };
            }
            """);

        //Act
        await Button("Take a picture").EvaluateAsync("button => { button.click(); button.click(); }");

        //Assert
        await ExpectEditWindowAsync();
        await ConfirmPhotoAsync();
        Assert.That(await Page.EvaluateAsync<int>("() => window.pictures"), Is.EqualTo(1));
    }

    [Test]
    [Description("Verifies that a webcam that cannot be accessed displays a message, and that a local photo can still be used.")]
    public async Task Webcam_AccessDenied_ShouldDisplayMessage()
    {
        //Arrange
        await Page.AddInitScriptAsync("navigator.mediaDevices.getUserMedia = () => Promise.reject(new DOMException('Permission denied', 'NotAllowedError'));");

        //Act
        await OpenCreateAsync();

        //Assert
        await ExpectMessageAsync("The webcam could not be accessed. Allow it in the browser, or choose a local photo.");
        await Button("Take a picture").ClickAsync();
        await ExpectMessageAsync("The webcam is not available.");

        await ChooseFileAsync(red, green, blue, gray);
        await ConfirmPhotoAsync();
    }

    [Test]
    [Description("Verifies that the webcam is turned off when it is only allowed after the source of the photo was changed.")]
    public async Task Webcam_AllowedAfterSourceChange_ShouldTurnOff()
    {
        //Arrange
        await Page.AddInitScriptAsync("""
            const getUserMedia = navigator.mediaDevices.getUserMedia.bind(navigator.mediaDevices);
            navigator.mediaDevices.getUserMedia = async constraints => {
                window.testStream = await getUserMedia(constraints);
                await new Promise(resolve => window.allowWebcam = resolve);
                return window.testStream;
            };
            """);
        await OpenCreateAsync();
        await Page.WaitForFunctionAsync("() => window.allowWebcam");
        await LocalPhotoOption.CheckAsync();

        //Act
        await Page.EvaluateAsync("() => window.allowWebcam()");

        //Assert
        await Page.WaitForFunctionAsync("() => window.testStream.getVideoTracks()[0].readyState === 'ended'");
    }

    [Test]
    [Description("Verifies that a discarded photo is removed from the page and from the form.")]
    public async Task TakePicture_Discard_ShouldClearPhoto()
    {
        //Arrange
        await OpenCreateAsync();
        await TakePictureAsync();
        await ConfirmPhotoAsync();

        //Act
        await Button("Discard").ClickAsync();

        //Assert
        await Expect(PhotoField).ToHaveValueAsync("");
        await Expect(FinalPhoto).ToBeHiddenAsync();
    }

    [Test]
    [Description("Verifies that changing the source of the photo clears the current one, and that the webcam works again afterwards.")]
    public async Task ChangeSource_WithPhoto_ShouldClearPhoto()
    {
        //Arrange
        await OpenCreateAsync();
        await TakePictureAsync();
        await ConfirmPhotoAsync();

        //Act
        await LocalPhotoOption.CheckAsync();

        //Assert
        await Expect(PhotoField).ToHaveValueAsync("");
        await Expect(WebcamOption).Not.ToBeCheckedAsync();
        await Expect(Page.Locator("#divWebcam video")).ToBeHiddenAsync();

        await WebcamOption.CheckAsync();
        await Expect(LocalPhotoOption).Not.ToBeCheckedAsync();
        await Expect(Page.Locator("#divWebcam")).ToHaveCSSAsync("width", "225px");
        await TakePictureAsync();
        await ConfirmPhotoAsync();
        await Expect(PhotoField).Not.ToHaveValueAsync("");
    }

    [Test]
    [Description("Verifies that a photo that is not square is displayed as a square in the list and in the delete page, cropped instead of squeezed.")]
    public async Task Photo_NotSquare_ShouldBeCropped()
    {
        //Arrange
        await OpenCreateAsync();
        var photo = await CreatePhotoAsync([red, green, blue, gray], 400, 200);
        await LocalPhotoOption.CheckAsync();
        await SetFileAsync("photo.png", "image/png", Convert.FromBase64String(photo.Split(',')[1]));
        await ExpectEditWindowAsync();
        await ConfirmPhotoAsync();
        await FillFormAsync("Ana");

        //Act
        await Button("Insert").ClickAsync();

        //Assert
        await ExpectCroppedSquareAsync(Rows.Nth(1).Locator("img"));
        await Rows.Nth(1).GetByText("Delete").ClickAsync();
        await ExpectCroppedSquareAsync(Page.GetByAltText("Person image"));
    }

    [Test]
    [Description("Verifies that the data of the person cannot be selected or changed in the delete page.")]
    public async Task Delete_Fields_ShouldBeDisabled()
    {
        //Act
        await Link("Delete").ClickAsync();

        //Assert
        await Expect(Page.Locator("main .form-control")).ToHaveCountAsync(5);
        await Expect(Page.Locator("main .form-control:disabled")).ToHaveCountAsync(5);
    }

    [Test]
    [Description("Verifies that the deleted person is removed from the list.")]
    public async Task Delete_ExistingPerson_ShouldRemoveFromList()
    {
        //Arrange
        await Link("Delete").ClickAsync();
        await Expect(Page.Locator("#Name")).ToHaveValueAsync("Existing");

        //Act
        await Button("Delete").ClickAsync();

        //Assert
        await ExpectMessageAsync("Person successfully deleted!");
        await Expect(Rows).ToHaveTextAsync([new Regex("There is no record to be listed!", RegexOptions.IgnoreCase)]);
    }

    [Test]
    [Description("Verifies that a person already deleted by someone else returns to the list with a message.")]
    public async Task Delete_DeletedPerson_ShouldDisplayMessage()
    {
        //Arrange
        await Link("Delete").ClickAsync();
        await Expect(Page.Locator("#Name")).ToHaveValueAsync("Existing");
        await DeletePersonsAsync();

        //Act
        await Button("Delete").ClickAsync();

        //Assert
        await ExpectMessageAsync("Person not found!");
        await Expect(Rows).ToHaveTextAsync([new Regex("There is no record to be listed!", RegexOptions.IgnoreCase)]);
    }

    [Test]
    [Description("Verifies that the back button of the delete page returns to the list without deleting the person.")]
    public async Task Delete_Back_ShouldKeepPerson()
    {
        //Arrange
        await Link("Delete").ClickAsync();

        //Act
        await Link("Back to List").ClickAsync();

        //Assert
        await Expect(Rows).ToHaveCountAsync(1);
        await Expect(Rows.First).ToContainTextAsync("Existing");
    }

    private ILocator Rows => Page.Locator("tbody tr");

    private ILocator ValidationMessages => Page.Locator("#toast-container .toast-body > div");

    private ILocator InvalidFields => Page.Locator(".form-control.input-validation-error");

    private ILocator PhotoField => Page.Locator("[name=Image]");

    private ILocator FinalPhoto => Page.Locator("#imageResult img");

    private ILocator WebcamOption => Page.Locator("#radioWebcam");

    private ILocator LocalPhotoOption => Page.Locator("#radioInputFile");

    private ILocator FileInput => Page.Locator("input[type=file]");

    private ILocator EditWindow => Page.Locator("#modalImageCustomization");

    private ILocator EditedPhoto => Page.Locator("#bodyModalImageCustomization img");

    private Task ExpectMessageAsync(string message) => Expect(Page.GetByText(message)).ToBeVisibleAsync();

    private Task<double[]> GetPositionsAsync() => Page.EvaluateAsync<double[]>("() => [...document.querySelectorAll('main .form-control, main .btn')].map(x => x.getBoundingClientRect().top + window.scrollY)");

    private async Task OpenCreateAsync()
    {
        await Link("Insert person").ClickAsync();
        await Expect(Button("Insert")).ToBeVisibleAsync();
    }

    private static async Task ClickPositionAsync(ILocator element)
    {
        await element.ScrollIntoViewIfNeededAsync();
        var box = await element.BoundingBoxAsync();
        await element.Page.Mouse.ClickAsync(box.X + (box.Width / 2), box.Y + (box.Height / 2));
    }

    private static Task<bool> IsFocusedAsync(ILocator element) => element.EvaluateAsync<bool>("x => x === document.activeElement");

    private async Task FillFormAsync(string name)
    {
        await Page.Locator("#Name").FillAsync(name);
        await Page.Locator("#Birth").FillAsync("2000-01-02");
        await Page.Locator("#Email").FillAsync("ana@test.com");
        await Page.Locator("#Phone").FillAsync("(32) 93222-5555");
    }

    private async Task TakePictureAsync()
    {
        await WaitForWebcamAsync();
        await Button("Take a picture").ClickAsync();
        await ExpectEditWindowAsync();
    }

    private Task WaitForWebcamAsync() => Page.WaitForFunctionAsync("() => Webcam.live && document.querySelector('#divWebcam video')?.readyState >= 2");

    private async Task ChooseFileAsync(params string[] colors)
    {
        var photo = await CreatePhotoAsync(colors);

        await LocalPhotoOption.CheckAsync();
        await SetFileAsync("photo.png", "image/png", Convert.FromBase64String(photo.Split(',')[1]));
        await ExpectEditWindowAsync();
    }

    private Task SetFileAsync(string name, string mimeType, byte[] content) => FileInput.SetInputFilesAsync(new FilePayload { Name = name, MimeType = mimeType, Buffer = content });

    private async Task ExpectEditWindowAsync()
    {
        await Expect(EditedPhoto).ToBeVisibleAsync();
        await Expect(EditWindow).ToBeFocusedAsync();
    }

    private async Task EditPhotoAsync(string edit)
    {
        var previousPhoto = await EditedPhoto.GetAttributeAsync("src");
        await Button(edit).ClickAsync();
        await Expect(EditedPhoto).Not.ToHaveAttributeAsync("src", previousPhoto);
        await EditedPhoto.EvaluateAsync("x => x.decode()");
    }

    private async Task ConfirmPhotoAsync()
    {
        await Button("Confirm").ClickAsync();
        await Expect(Page.Locator(".modal-backdrop")).ToHaveCountAsync(0);
        await Expect(PhotoField).Not.ToHaveValueAsync("");
    }

    private static async Task ExpectCroppedSquareAsync(ILocator image)
    {
        await Expect(image).ToHaveCSSAsync("object-fit", "cover");
        var box = await image.BoundingBoxAsync();
        Assert.That(box.Width, Is.EqualTo(box.Height).Within(1));
    }

    private static async Task<string> GetBase64Async(ILocator image)
    {
        var source = await image.GetAttributeAsync("src");
        return source.Split(',')[1].Trim();
    }

    private async Task<string[]> GetFormColorsAsync() => await GetColorsAsync($"data:image/png;base64,{await PhotoField.InputValueAsync()}");
}

//==================================================================================================================================
//========================================================= TestCaseSource =========================================================
//==================================================================================================================================

file static class PersonPageTestCaseSource
{
    public static readonly object[] Create_InvalidField_ShouldDisplayMessage =
    [
        new object[] { "#Name", "", "The Name field is required" },
        new object[] { "#Name", "   ", "The Name field is required" },
        new object[] { "#Name", "A", "The Name field must have between 2 and 50 characters." },
        new object[] { "#Birth", "", "The Birth field is required" },
        new object[] { "#Birth", "1899-12-31", "The Birth field must be between 01/01/1900 and today." },
        new object[] { "#Birth", $"{DateTime.Today.AddDays(1):yyyy-MM-dd}", "The Birth field must be between 01/01/1900 and today." },
        new object[] { "#Email", "ana", "Invalid format for the email entered." },
        new object[] { "#Email", "ana@test", "Invalid format for the email entered." },
        new object[] { "#Phone", "", "The Phone field is required" },
        new object[] { "#Phone", "323222555", "The Phone field must have a valid area code, such as (32) 3222-5555 or (32) 93222-5555." },
        new object[] { "#Phone", "2332225555", "The Phone field must have a valid area code, such as (32) 3222-5555 or (32) 93222-5555." }
    ];

    public static readonly object[] EditPhoto_OneEdit_ShouldChangePixels =
    [
        new object[] { new[] { "ff0000", "00ff00", "0000ff", "808080" }, "Rotate right", new[] { "0000ff", "ff0000", "808080", "00ff00" } },
        new object[] { new[] { "ff0000", "00ff00", "0000ff", "808080" }, "Rotate left", new[] { "00ff00", "808080", "ff0000", "0000ff" } },
        new object[] { new[] { "000000", "404040", "808080", "ffffff" }, "Increase brightness", new[] { "000000", "434343", "868686", "ffffff" } },
        new object[] { new[] { "000000", "404040", "808080", "ffffff" }, "Decrease brightness", new[] { "000000", "3d3d3d", "7a7a7a", "f2f2f2" } },
        new object[] { new[] { "ff0000", "00ff00", "0000ff", "808080" }, "Black and white", new[] { "363636", "b6b6b6", "121212", "808080" } }
    ];

    public static readonly object[] ChooseFile_InvalidFile_ShouldDisplayMessage =
    [
        new object[] { "text.txt", "text/plain", "text" },
        new object[] { "damaged.png", "image/png", "text" },
        new object[] { "drawing.svg", "image/svg+xml", "<svg xmlns='http://www.w3.org/2000/svg' width='10' height='10'></svg>" }
    ];

    public static readonly object[] ChooseFile_OtherFormat_ShouldDisplayMessage =
    [
        new object[] { "photo.webp", "image/webp" },
        new object[] { "renamed.png", "image/png" }
    ];

    public static readonly object[] ChooseFile_AllowedFormat_ShouldInsertPerson =
    [
        new object[] { "photo.png", "image/png" },
        new object[] { "photo.jpg", "image/jpeg" }
    ];

    public static readonly object[] TakePicture_WebcamProportion_ShouldCropCenter =
    [
        new object[] { 640, 360 },
        new object[] { 640, 480 },
        new object[] { 360, 640 },
        new object[] { 480, 480 }
    ];
}
