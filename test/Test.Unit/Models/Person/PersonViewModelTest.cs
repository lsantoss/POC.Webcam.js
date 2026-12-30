using POC.Webcam.js.Models.Person;
using System.ComponentModel.DataAnnotations;

namespace POC.Webcam.js.Test.Unit.Models.Person;

[TestFixture]
[TestOf(typeof(PersonViewModel))]
[Category("Unit")]
internal class PersonViewModelTest
{
    [Test]
    [Description("Verifies that a new person has the default values.")]
    public void Constructor_WithoutParameters_ShouldSetDefaultValues()
    {
        //Act
        var person = new PersonViewModel();

        //Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(person.Id, Is.Zero);
            Assert.That(person.Name, Is.Null);
            Assert.That(person.Birth, Is.Null);
            Assert.That(person.Email, Is.Null);
            Assert.That(person.Phone, Is.Null);
            Assert.That(person.Image, Is.Null);
        }
    }

    [Test]
    [Description("Verifies that a person with all the fields within their limits is valid.")]
    [TestCaseSource(typeof(PersonViewModelTestCaseSource), nameof(PersonViewModelTestCaseSource.Validate_FilledFields_ShouldBeValid))]
    public void Validate_FilledFields_ShouldBeValid(PersonViewModel person)
    {
        //Act
        var results = Validate(person);

        //Assert
        Assert.That(results, Is.Empty);
    }

    [Test]
    [Description("Verifies that a person with a missing or invalid value is not valid, with the message of the field.")]
    [TestCaseSource(typeof(PersonViewModelTestCaseSource), nameof(PersonViewModelTestCaseSource.Validate_InvalidField_ShouldReturnMessage))]
    public void Validate_InvalidField_ShouldReturnMessage(PersonViewModel person, string expectedField, string expectedMessage)
    {
        //Act
        var results = Validate(person);

        //Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(results.SelectMany(x => x.MemberNames), Is.All.EqualTo(expectedField).And.Not.Empty);
            Assert.That(results.Select(x => x.ErrorMessage), Is.All.EqualTo(expectedMessage).And.Not.Empty);
        }
    }

    [Test]
    [Description("Verifies that only the area codes that exist in Brazil are valid.")]
    public void Validate_EachAreaCode_ShouldAcceptOnlyExisting()
    {
        //Act
        var areaCodes = Enumerable.Range(0, 100).Where(x => Validate(PersonViewModelTestCaseSource.CreatePerson(person => person.Phone = $"({x:00}) 3222-5555")).Count == 0);

        //Assert
        Assert.That(areaCodes, Is.EqualTo(
        [
            11, 12, 13, 14, 15, 16, 17, 18, 19,
            21, 22, 24, 27, 28,
            31, 32, 33, 34, 35, 37, 38,
            41, 42, 43, 44, 45, 46, 47, 48, 49,
            51, 53, 54, 55,
            61, 62, 63, 64, 65, 66, 67, 68, 69,
            71, 73, 74, 75, 77, 79,
            81, 82, 83, 84, 85, 86, 87, 88, 89,
            91, 92, 93, 94, 95, 96, 97, 98, 99
        ]));
    }

    private static List<ValidationResult> Validate(PersonViewModel person)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(person, new ValidationContext(person), results, validateAllProperties: true);
        return results;
    }
}

//==================================================================================================================================
//========================================================= TestCaseSource =========================================================
//==================================================================================================================================

file static class PersonViewModelTestCaseSource
{
    public static readonly object[] Validate_FilledFields_ShouldBeValid =
    [
        new object[] { CreatePerson() },
        new object[] { CreatePerson(x => x.Id = long.MaxValue) },
        new object[] { CreatePerson(x => x.Name = "Li") },
        new object[] { CreatePerson(x => x.Name = new string('a', 50)) },
        new object[] { CreatePerson(x => x.Email = $"{new string('a', 44)}@b.com") },
        new object[] { CreatePerson(x => x.Email = "a@b.c") },
        new object[] { CreatePerson(x => x.Email = "ana.silva+poc@mail.test.com.br") },
        new object[] { CreatePerson(x => x.Phone = "(32) 3222-5555") },
        new object[] { CreatePerson(x => x.Image = "/9j/4AAQ") }
    ];

    public static readonly object[] Validate_InvalidField_ShouldReturnMessage =
    [
        new object[] { CreatePerson(x => x.Id = -1), "Id", "The Id field must be greater than or equal to 0 and less than 9223372036854775807." },
        new object[] { CreatePerson(x => x.Name = null), "Name", "The Name field is required" },
        new object[] { CreatePerson(x => x.Name = string.Empty), "Name", "The Name field is required" },
        new object[] { CreatePerson(x => x.Name = " "), "Name", "The Name field is required" },
        new object[] { CreatePerson(x => x.Name = "A"), "Name", "The Name field must have between 2 and 50 characters." },
        new object[] { CreatePerson(x => x.Name = new string('a', 51)), "Name", "The Name field must have between 2 and 50 characters." },
        new object[] { CreatePerson(x => x.Birth = null), "Birth", "The Birth field is required" },
        new object[] { CreatePerson(x => x.Birth = new DateTime(1899, 12, 31)), "Birth", "The Birth field must be between 01/01/1900 and today." },
        new object[] { CreatePerson(x => x.Birth = DateTime.Today.AddDays(1)), "Birth", "The Birth field must be between 01/01/1900 and today." },
        new object[] { CreatePerson(x => x.Email = null), "Email", "The Email field is required" },
        new object[] { CreatePerson(x => x.Email = "ana"), "Email", "Invalid format for the email entered." },
        new object[] { CreatePerson(x => x.Email = "ana@test"), "Email", "Invalid format for the email entered." },
        new object[] { CreatePerson(x => x.Email = "ana@test."), "Email", "Invalid format for the email entered." },
        new object[] { CreatePerson(x => x.Email = "ana silva@test.com"), "Email", "Invalid format for the email entered." },
        new object[] { CreatePerson(x => x.Email = $"{new string('a', 45)}@b.com"), "Email", "The Email field cannot exceed 50 characters." },
        new object[] { CreatePerson(x => x.Phone = null), "Phone", "The Phone field is required" },
        new object[] { CreatePerson(x => x.Phone = "3232225555"), "Phone", "The Phone field must have a valid area code, such as (32) 3222-5555 or (32) 93222-5555." },
        new object[] { CreatePerson(x => x.Phone = "32 3222-5555"), "Phone", "The Phone field must have a valid area code, such as (32) 3222-5555 or (32) 93222-5555." },
        new object[] { CreatePerson(x => x.Phone = "(32)3222-5555"), "Phone", "The Phone field must have a valid area code, such as (32) 3222-5555 or (32) 93222-5555." },
        new object[] { CreatePerson(x => x.Phone = "(02) 3222-5555"), "Phone", "The Phone field must have a valid area code, such as (32) 3222-5555 or (32) 93222-5555." },
        new object[] { CreatePerson(x => x.Phone = "(32) 1222-5555"), "Phone", "The Phone field must have a valid area code, such as (32) 3222-5555 or (32) 93222-5555." },
        new object[] { CreatePerson(x => x.Phone = "(32) 83222-5555"), "Phone", "The Phone field must have a valid area code, such as (32) 3222-5555 or (32) 93222-5555." },
        new object[] { CreatePerson(x => x.Phone = "(32) 3222-55555"), "Phone", "The Phone field must have a valid area code, such as (32) 3222-5555 or (32) 93222-5555." },
        new object[] { CreatePerson(x => x.Phone = "(32) 3222-555a"), "Phone", "The Phone field must have a valid area code, such as (32) 3222-5555 or (32) 93222-5555." },
        new object[] { CreatePerson(x => x.Image = null), "Image", "The Image field is required" },
        new object[] { CreatePerson(x => x.Image = string.Empty), "Image", "The Image field is required" },
        new object[] { CreatePerson(x => x.Image = "not base64"), "Image", "The Image field is not a valid image." },
        new object[] { CreatePerson(x => x.Image = "aW1hZ2U="), "Image", "The Image field is not a valid image." },
        new object[] { CreatePerson(x => x.Image = "/9j/".PadRight(20 * 1024 * 1024 + 4, 'A')), "Image", "The photo cannot exceed 15 MB." }
    ];

    public static PersonViewModel CreatePerson(Action<PersonViewModel> change = null)
    {
        var person = new PersonViewModel
        {
            Name = "Ana",
            Birth = new DateTime(1990, 5, 20),
            Email = "ana@test.com",
            Phone = "(32) 93222-5555",
            Image = "iVBORw0KGgo="
        };

        change?.Invoke(person);
        return person;
    }
}
