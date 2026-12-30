using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using POC.Webcam.js.Controllers.Person;
using System.Net;
using System.Text.RegularExpressions;

namespace POC.Webcam.js.Test.Integration.Controllers.Person;

[TestFixture]
[TestOf(typeof(PersonController))]
[Category("Integration")]
internal class PersonControllerTest
{
    private WebApplicationFactory<Program> _factory;
    private HttpClient _client;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        _factory = new WebApplicationFactory<Program>();
        _client = _factory.CreateClient();
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [SetUp]
    public async Task SetUp()
    {
        var html = await _client.GetStringAsync("/");

        foreach (Match match in Regex.Matches(html, "/Person/Delete/[0-9]+"))
            await PostAsync(match.Value, []);
    }

    [Test]
    [Description("Verifies that the home page has the title, the header, the footer with the current year and the empty list of persons.")]
    [TestCaseSource(typeof(PersonControllerTestCaseSource), nameof(PersonControllerTestCaseSource.Index_WithoutPersons_ShouldReturnPageWithEmptyList))]
    public async Task Index_WithoutPersons_ShouldReturnPageWithEmptyList(string url)
    {
        //Act
        var html = await _client.GetStringAsync(url);

        //Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(html, Does.Contain("<title>POC.Webcam.js</title>"));
            Assert.That(html, Does.Match(@"(?s)<header>.*POC\.Webcam\.js.*</header>"));
            Assert.That(html, Does.Match($"(?s)<footer.*&copy; {DateTime.Now.Year} - .*</footer>"));
            Assert.That(html, Does.Contain("There is no record to be listed!"));
        }
    }

    [Test]
    [Description("Verifies that the list has the data of each person.")]
    public async Task Index_ManyPersons_ShouldReturnPersons()
    {
        //Arrange
        await CreatePersonAsync("Ana");
        await CreatePersonAsync("Bruno");

        //Act
        var html = await _client.GetStringAsync("/");

        //Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(html, Does.Match("(?s)Ana.*Bruno"));
            Assert.That(html, Does.Contain("ana@test.com"));
            Assert.That(html, Does.Contain("(32) 93222-5555"));
            Assert.That(html, Does.Match("src=\"data:image/png;base64, ?iVBORw0KGgo=\""));
            Assert.That(html, Does.Contain("/Person/Delete/1"));
            Assert.That(html, Does.Contain("/Person/Delete/2"));
            Assert.That(html, Does.Not.Contain("There is no record to be listed!"));
        }
    }

    [Test]
    [Description("Verifies that a name with HTML is returned as text.")]
    public async Task Index_NameWithHtml_ShouldReturnEncodedName()
    {
        //Arrange
        await CreatePersonAsync("<b>Ana</b>");

        //Act
        var html = await _client.GetStringAsync("/");

        //Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(html, Does.Contain("&lt;b&gt;Ana&lt;/b&gt;"));
            Assert.That(html, Does.Not.Contain("<b>Ana</b>"));
        }
    }

    [Test]
    [Description("Verifies that the birth is displayed in the same format, no matter the culture of the server.")]
    [TestCaseSource(typeof(PersonControllerTestCaseSource), nameof(PersonControllerTestCaseSource.Index_AnyCulture_ShouldReturnBirthInSameFormat))]
    public async Task Index_AnyCulture_ShouldReturnBirthInSameFormat(string culture)
    {
        //Arrange
        await CreatePersonAsync("Ana");
        await using var factory = _factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddTransient<IStartupFilter>(_ => new CultureStartupFilter(culture))));
        using var client = factory.CreateClient();

        //Act
        var html = await client.GetStringAsync("/");

        //Assert
        Assert.That(html, Does.Match(@">\s*20/05/1990\s*<"));
    }

    [Test]
    [Description("Verifies that the create form has all the fields, with the rules that the browser validates.")]
    [TestCaseSource(typeof(PersonControllerTestCaseSource), nameof(PersonControllerTestCaseSource.Create_WithoutRequest_ShouldReturnFormWithField))]
    public async Task Create_WithoutRequest_ShouldReturnFormWithField(string field, string expectedMessage)
    {
        //Act
        var html = await _client.GetStringAsync("/Person/Create");

        //Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(html, Does.Contain("Insert Person"));
            Assert.That(html, Does.Match($"<input[^>]*data-val-required=\"{expectedMessage}\"[^>]*name=\"{field}\""));
        }
    }

    [Test]
    [Description("Verifies that a valid person is displayed in the list, with the message only in the first response.")]
    public async Task Create_ValidForm_ShouldReturnListWithMessageOnce()
    {
        //Act
        using var response = await CreatePersonAsync("Ana");

        //Assert
        var html = await response.Content.ReadAsStringAsync();
        var nextHtml = await _client.GetStringAsync("/");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.RequestMessage.RequestUri.AbsolutePath, Is.EqualTo("/"));
            Assert.That(html, Does.Contain("Person added successfully!"));
            Assert.That(html, Does.Contain("Ana"));
            Assert.That(nextHtml, Does.Not.Contain("Person added successfully!"));
            Assert.That(nextHtml, Does.Contain("Ana"));
        }
    }

    [Test]
    [Description("Verifies that a photo of a few megabytes is accepted.")]
    public async Task Create_LargeImage_ShouldInsertPerson()
    {
        //Arrange
        var image = $"/9j/{Convert.ToBase64String(new byte[6 * 1024 * 1024])}";

        //Act
        using var response = await CreatePersonAsync("Ana", image);

        //Assert
        Assert.That(await response.Content.ReadAsStringAsync(), Does.Contain("Person added successfully!"));
    }

    [Test]
    [Description("Verifies that a person with an invalid field is not inserted, returning to the form with the message and the other fields.")]
    [TestCaseSource(typeof(PersonControllerTestCaseSource), nameof(PersonControllerTestCaseSource.Create_InvalidField_ShouldReturnFormWithMessage))]
    public async Task Create_InvalidField_ShouldReturnFormWithMessage(string field, string value, string expectedMessage)
    {
        //Arrange
        var form = CreateForm("Ana");
        form[field] = value;

        //Act
        using var response = await PostAsync("/Person/Create", form);

        //Assert
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        var otherField = field == "Email" ? "value=\"Ana\"" : "value=\"ana@test.com\"";
        using (Assert.EnterMultipleScope())
        {
            Assert.That(html, Does.Contain("Insert Person"));
            Assert.That(html, Does.Match($"<span class=\"visually-hidden field-validation-error\"[^>]*data-valmsg-for=\"{field}\"[^>]*>{Regex.Escape(expectedMessage)}</span>"));
            Assert.That(html, Does.Contain(otherField));
            Assert.That(await _client.GetStringAsync("/"), Does.Contain("There is no record to be listed!"));
        }
    }

    [Test]
    [Description("Verifies that a request without a field is not valid, instead of using a default value.")]
    [TestCaseSource(typeof(PersonControllerTestCaseSource), nameof(PersonControllerTestCaseSource.Create_MissingField_ShouldReturnFormWithMessage))]
    public async Task Create_MissingField_ShouldReturnFormWithMessage(string field, string expectedMessage)
    {
        //Arrange
        var form = CreateForm("Ana");
        form.Remove(field);

        //Act
        using var response = await PostAsync("/Person/Create", form);

        //Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(await response.Content.ReadAsStringAsync(), Does.Contain($">{expectedMessage}</span>"));
            Assert.That(await _client.GetStringAsync("/"), Does.Contain("There is no record to be listed!"));
        }
    }

    [Test]
    [Description("Verifies that the photo is displayed again in the form when only another field is invalid.")]
    [TestCaseSource(typeof(PersonControllerTestCaseSource), nameof(PersonControllerTestCaseSource.Create_InvalidForm_ShouldReturnOnlyValidPhoto))]
    public async Task Create_InvalidForm_ShouldReturnOnlyValidPhoto(string image, bool expectedPhoto)
    {
        //Act
        using var response = await CreatePersonAsync("", image);

        //Assert
        var html = await response.Content.ReadAsStringAsync();
        Assert.That(html.Contains("src=\"data:"), Is.EqualTo(expectedPhoto));
    }

    [Test]
    [Description("Verifies that a request without the token of the form is rejected, without changing the persons.")]
    [TestCaseSource(typeof(PersonControllerTestCaseSource), nameof(PersonControllerTestCaseSource.Post_WithoutToken_ShouldReturnBadRequest))]
    public async Task Post_WithoutToken_ShouldReturnBadRequest(string url)
    {
        //Arrange
        await CreatePersonAsync("Ana");
        using var content = new FormUrlEncodedContent(CreateForm("Bruno"));

        //Act
        using var response = await _client.PostAsync(url, content);

        //Assert
        var html = await _client.GetStringAsync("/");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(html, Does.Contain("Ana"));
            Assert.That(html, Does.Not.Contain("Bruno"));
        }
    }

    [Test]
    [Description("Verifies that the delete page has the data of the person.")]
    public async Task Delete_ExistingId_ShouldReturnPageWithPerson()
    {
        //Arrange
        await CreatePersonAsync("Ana");

        //Act
        var html = await _client.GetStringAsync("/Person/Delete/1");

        //Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(html, Does.Contain("Delete Person"));
            Assert.That(html, Does.Match("id=\"Id\"[^>]* value=\"1\""));
            Assert.That(html, Does.Contain("value=\"Ana\""));
            Assert.That(html, Does.Contain("value=\"1990-05-20\""));
            Assert.That(html, Does.Contain("value=\"ana@test.com\""));
            Assert.That(html, Does.Contain("value=\"(32) 93222-5555\""));
            Assert.That(html, Does.Match("src=\"data:image/png;base64, ?iVBORw0KGgo=\""));
        }
    }

    [Test]
    [Description("Verifies that only the deleted person is removed from the list, with a message.")]
    public async Task Delete_WithForm_ExistingId_ShouldReturnListWithoutPerson()
    {
        //Arrange
        await CreatePersonAsync("Ana");
        await CreatePersonAsync("Bruno");

        //Act
        using var response = await PostAsync("/Person/Delete/2", []);

        //Assert
        var html = await response.Content.ReadAsStringAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.RequestMessage.RequestUri.AbsolutePath, Is.EqualTo("/"));
            Assert.That(html, Does.Contain("Person successfully deleted!"));
            Assert.That(html, Does.Not.Contain("Bruno"));
            Assert.That(html, Does.Contain("Ana"));
        }
    }

    [Test]
    [Description("Verifies that an id that does not exist returns to the list with a message, without changing the persons.")]
    [TestCaseSource(typeof(PersonControllerTestCaseSource), nameof(PersonControllerTestCaseSource.Delete_UnknownId_ShouldReturnListWithMessage))]
    public async Task Delete_UnknownId_ShouldReturnListWithMessage(string method, string url)
    {
        //Arrange
        await CreatePersonAsync("Ana");

        //Act
        using var response = method == "GET" ? await _client.GetAsync(url) : await PostAsync(url, []);

        //Assert
        var html = await response.Content.ReadAsStringAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.RequestMessage.RequestUri.AbsolutePath, Is.EqualTo("/"));
            Assert.That(html, Does.Contain("Person not found!"));
            Assert.That(html, Does.Contain("Ana"));
        }
    }

    private static Dictionary<string, string> CreateForm(string name, string image = "iVBORw0KGgo=")
    {
        return new Dictionary<string, string>
        {
            ["Name"] = name,
            ["Birth"] = "1990-05-20",
            ["Email"] = "ana@test.com",
            ["Phone"] = "(32) 93222-5555",
            ["Image"] = image
        };
    }

    private Task<HttpResponseMessage> CreatePersonAsync(string name, string image = "iVBORw0KGgo=") => PostAsync("/Person/Create", CreateForm(name, image));

    private async Task<HttpResponseMessage> PostAsync(string url, Dictionary<string, string> form)
    {
        var html = await _client.GetStringAsync("/Person/Create");
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]* value=\"([^\"]+)\"").Groups[1].Value;

        using var content = new MultipartFormDataContent { { new StringContent(token), "__RequestVerificationToken" } };
        foreach (var (field, value) in form)
            content.Add(new StringContent(value), field);

        return await _client.PostAsync(url, content);
    }
}

//==================================================================================================================================
//========================================================= TestCaseSource =========================================================
//==================================================================================================================================

file class CultureStartupFilter(string culture) : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
    {
        return app =>
        {
            app.UseRequestLocalization(culture);
            next(app);
        };
    }
}

file static class PersonControllerTestCaseSource
{
    public static readonly object[] Index_WithoutPersons_ShouldReturnPageWithEmptyList =
    [
        new object[] { "/" },
        new object[] { "/Person" },
        new object[] { "/Person/Index" }
    ];

    public static readonly object[] Index_AnyCulture_ShouldReturnBirthInSameFormat =
    [
        new object[] { "pt-BR" },
        new object[] { "en-US" },
        new object[] { "de-DE" }
    ];

    public static readonly object[] Create_WithoutRequest_ShouldReturnFormWithField =
    [
        new object[] { "Name", "The Name field is required" },
        new object[] { "Birth", "The Birth field is required" },
        new object[] { "Email", "The Email field is required" },
        new object[] { "Phone", "The Phone field is required" },
        new object[] { "Image", "The Image field is required" }
    ];

    public static readonly object[] Create_InvalidField_ShouldReturnFormWithMessage =
    [
        new object[] { "Name", " ", "The Name field is required" },
        new object[] { "Name", "A", "The Name field must have between 2 and 50 characters." },
        new object[] { "Name", new string('a', 51), "The Name field must have between 2 and 50 characters." },
        new object[] { "Birth", string.Empty, "The Birth field is required" },
        new object[] { "Birth", "not a date", "The value 'not a date' is not valid for Birth." },
        new object[] { "Birth", "1899-12-31", "The Birth field must be between 01/01/1900 and today." },
        new object[] { "Birth", $"{DateTime.Today.AddDays(1):yyyy-MM-dd}", "The Birth field must be between 01/01/1900 and today." },
        new object[] { "Email", "ana", "Invalid format for the email entered." },
        new object[] { "Email", "ana@test", "Invalid format for the email entered." },
        new object[] { "Phone", string.Empty, "The Phone field is required" },
        new object[] { "Phone", "3232225555", "The Phone field must have a valid area code, such as (32) 3222-5555 or (32) 93222-5555." },
        new object[] { "Phone", "(23) 3222-5555", "The Phone field must have a valid area code, such as (32) 3222-5555 or (32) 93222-5555." },
        new object[] { "Image", string.Empty, "The Image field is required" },
        new object[] { "Image", "not base64", "The Image field is not a valid image." },
        new object[] { "Image", "aW1hZ2U=", "The Image field is not a valid image." }
    ];

    public static readonly object[] Create_MissingField_ShouldReturnFormWithMessage =
    [
        new object[] { "Name", "The Name field is required" },
        new object[] { "Birth", "The Birth field is required" },
        new object[] { "Email", "The Email field is required" },
        new object[] { "Phone", "The Phone field is required" },
        new object[] { "Image", "The Image field is required" }
    ];

    public static readonly object[] Create_InvalidForm_ShouldReturnOnlyValidPhoto =
    [
        new object[] { "iVBORw0KGgo=", true },
        new object[] { "iVBORw0KGgo", false },
        new object[] { "", false }
    ];

    public static readonly object[] Post_WithoutToken_ShouldReturnBadRequest =
    [
        new object[] { "/Person/Create" },
        new object[] { "/Person/Delete/1" }
    ];

    public static readonly object[] Delete_UnknownId_ShouldReturnListWithMessage =
    [
        new object[] { "GET", "/Person/Delete/99" },
        new object[] { "GET", "/Person/Delete" },
        new object[] { "POST", "/Person/Delete/99" }
    ];
}
