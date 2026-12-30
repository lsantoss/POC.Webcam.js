using Microsoft.AspNetCore.Mvc;
using POC.Webcam.js.Models.Person;

namespace POC.Webcam.js.Controllers.Person;

public class PersonController : Controller
{
    private static readonly List<PersonViewModel> _personList = [];

    [HttpGet]
    public IActionResult Index()
    {
        var result = _personList.OrderBy(x => x.Id);
        return View(result);
    }

    [HttpGet]
    public IActionResult Create() => View();

    [HttpPost]
    public IActionResult Create(PersonViewModel person)
    {
        if (!ModelState.IsValid)
            return View(person);

        person.Id = _personList.Count > 0 ? _personList.Max(x => x.Id) + 1 : 1;
        _personList.Add(person);

        TempData["toast-success"] = "Person added successfully!";
        return RedirectToAction("Index");
    }

    [HttpGet]
    public IActionResult Delete(long id)
    {
        var person = _personList.FirstOrDefault(x => x.Id == id);
        if (person == null)
            return PersonNotFound();

        return View(person);
    }

    [HttpPost]
    public IActionResult Delete(long id, IFormCollection collection)
    {
        var person = _personList.FirstOrDefault(x => x.Id == id);
        if (person == null)
            return PersonNotFound();

        _personList.Remove(person);

        TempData["toast-success"] = "Person successfully deleted!";
        return RedirectToAction("Index");
    }

    private RedirectToActionResult PersonNotFound()
    {
        TempData["toast-error"] = "Person not found!";
        return RedirectToAction("Index");
    }
}
