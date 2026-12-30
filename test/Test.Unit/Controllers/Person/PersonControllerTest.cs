using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using POC.Webcam.js.Controllers.Person;
using POC.Webcam.js.Models.Person;

namespace POC.Webcam.js.Test.Unit.Controllers.Person;

[TestFixture]
[TestOf(typeof(PersonController))]
[Category("Unit")]
internal class PersonControllerTest
{
    [SetUp]
    public void SetUp()
    {
        using var controller = CreateController();

        foreach (var person in GetPersons(controller))
            controller.Delete(person.Id, null);
    }

    [Test]
    [Description("Verifies that the view has no persons when none was inserted.")]
    public void Index_WithoutPersons_ShouldReturnEmptyModel()
    {
        //Arrange
        using var controller = CreateController();

        //Act
        var result = (ViewResult)controller.Index();

        //Assert
        Assert.That(result.Model, Is.Empty);
    }

    [Test]
    [Description("Verifies that the view has the persons sorted by id.")]
    public void Index_ManyPersons_ShouldReturnPersonsSortedById()
    {
        //Arrange
        using var controller = CreateControllerWithPersons(3);

        //Act
        var result = (ViewResult)controller.Index();

        //Assert
        Assert.That(((IEnumerable<PersonViewModel>)result.Model).Select(x => x.Id), Is.EqualTo(new long[] { 1, 2, 3 }));
    }

    [Test]
    [Description("Verifies that the create form is returned without a person.")]
    public void Create_WithoutRequest_ShouldReturnEmptyForm()
    {
        //Arrange
        using var controller = CreateController();

        //Act
        var result = (ViewResult)controller.Create();

        //Assert
        Assert.That(result.Model, Is.Null);
    }

    [Test]
    [Description("Verifies that a valid person is inserted, returning to the list with a message.")]
    public void Create_WithPerson_ValidPerson_ShouldInsertPerson()
    {
        //Arrange
        using var controller = CreateController();
        var person = CreatePerson();

        //Act
        var result = (RedirectToActionResult)controller.Create(person);

        //Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.ActionName, Is.EqualTo("Index"));
            Assert.That(controller.TempData.Values, Is.EqualTo(["Person added successfully!"]));
            Assert.That(GetPersons(controller), Is.EqualTo([person]));
            Assert.That(person.Id, Is.EqualTo(1));
        }
    }

    [Test]
    [Description("Verifies that the id of a new person follows the highest one, ignoring the id of the request.")]
    public void Create_WithPerson_ExistingPersons_ShouldUseNextId()
    {
        //Arrange
        using var controller = CreateControllerWithPersons(2);
        controller.Delete(1, null);
        var person = CreatePerson();
        person.Id = 50;

        //Act
        controller.Create(person);

        //Assert
        Assert.That(GetPersons(controller).Select(x => x.Id), Is.EqualTo(new long[] { 2, 3 }));
    }

    [Test]
    [Description("Verifies that an invalid person is not inserted, returning to the form with the data of the request.")]
    public void Create_WithPerson_InvalidPerson_ShouldReturnFormWithPerson()
    {
        //Arrange
        using var controller = CreateController();
        controller.ModelState.AddModelError("Name", "The Name field is required");
        var person = CreatePerson();

        //Act
        var result = (ViewResult)controller.Create(person);

        //Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Model, Is.SameAs(person));
            Assert.That(controller.TempData, Is.Empty);
            Assert.That(GetPersons(controller), Is.Empty);
        }
    }

    [Test]
    [Description("Verifies that the delete page has the person of the given id.")]
    public void Delete_ExistingId_ShouldReturnPerson()
    {
        //Arrange
        using var controller = CreateControllerWithPersons(2);

        //Act
        var result = (ViewResult)controller.Delete(2);

        //Assert
        Assert.That(((PersonViewModel)result.Model).Id, Is.EqualTo(2));
    }

    [Test]
    [Description("Verifies that the delete page of an id that does not exist returns to the list with a message.")]
    [TestCaseSource(typeof(PersonControllerTestCaseSource), nameof(PersonControllerTestCaseSource.Delete_UnknownId_ShouldReturnToListWithMessage))]
    public void Delete_UnknownId_ShouldReturnToListWithMessage(long id)
    {
        //Arrange
        using var controller = CreateControllerWithPersons(1);

        //Act
        var result = (RedirectToActionResult)controller.Delete(id);

        //Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.ActionName, Is.EqualTo("Index"));
            Assert.That(controller.TempData.Values, Is.EqualTo(["Person not found!"]));
        }
    }

    [Test]
    [Description("Verifies that only the person of the given id is deleted, returning to the list with a message.")]
    public void Delete_WithForm_ExistingId_ShouldDeletePerson()
    {
        //Arrange
        using var controller = CreateControllerWithPersons(3);

        //Act
        var result = (RedirectToActionResult)controller.Delete(2, null);

        //Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.ActionName, Is.EqualTo("Index"));
            Assert.That(controller.TempData.Values, Is.EqualTo(["Person successfully deleted!"]));
            Assert.That(GetPersons(controller).Select(x => x.Id), Is.EqualTo(new long[] { 1, 3 }));
        }
    }

    [Test]
    [Description("Verifies that no person is deleted when the id does not exist, returning to the list with a message.")]
    [TestCaseSource(typeof(PersonControllerTestCaseSource), nameof(PersonControllerTestCaseSource.Delete_WithForm_UnknownId_ShouldKeepPersons))]
    public void Delete_WithForm_UnknownId_ShouldKeepPersons(long id)
    {
        //Arrange
        using var controller = CreateControllerWithPersons(1);

        //Act
        var result = (RedirectToActionResult)controller.Delete(id, null);

        //Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.ActionName, Is.EqualTo("Index"));
            Assert.That(controller.TempData.Values, Is.EqualTo(["Person not found!"]));
            Assert.That(GetPersons(controller).Select(x => x.Id), Is.EqualTo(new long[] { 1 }));
        }
    }

    private static PersonViewModel CreatePerson() => new() { Name = "Ana" };

    private static PersonController CreateController() => new() { TempData = new TempDataDictionary(new DefaultHttpContext(), new EmptyTempDataProvider()) };

    private static PersonController CreateControllerWithPersons(int count)
    {
        var controller = CreateController();

        for (var i = 0; i < count; i++)
            controller.Create(CreatePerson());

        controller.TempData.Clear();
        return controller;
    }

    private static List<PersonViewModel> GetPersons(PersonController controller) => [.. (IEnumerable<PersonViewModel>)((ViewResult)controller.Index()).Model];
}

//==================================================================================================================================
//========================================================= TestCaseSource =========================================================
//==================================================================================================================================

// Outside a request there is no cookie to keep the messages in.
file class EmptyTempDataProvider : ITempDataProvider
{
    public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();

    public void SaveTempData(HttpContext context, IDictionary<string, object> values)
    {
    }
}

file static class PersonControllerTestCaseSource
{
    public static readonly object[] Delete_UnknownId_ShouldReturnToListWithMessage =
    [
        new object[] { -1L },
        new object[] { 0L },
        new object[] { 2L }
    ];

    public static readonly object[] Delete_WithForm_UnknownId_ShouldKeepPersons =
    [
        new object[] { -1L },
        new object[] { 0L },
        new object[] { 2L }
    ];
}
