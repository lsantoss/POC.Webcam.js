# Dependencies

This guide lists the dependencies of `POC.Webcam.js` and explains how to update the front-end libraries.

---

## Server

- Microsoft.AspNetCore.Mvc.Razor.RuntimeCompilation
- Microsoft.VisualStudio.Azure.Containers.Tools.Targets

---

## Front-end

- Bootstrap
- jQuery
- jQuery Validation
- jQuery Validation Unobtrusive
- WebcamJS

### Updating a library

Change its version in `src/POC.Webcam.js/libman.json` and run in the same folder:

```powershell
dotnet tool install -g Microsoft.Web.LibraryManager.Cli
libman restore
```

In Visual Studio, right-click `libman.json` and select "Restore Client-Side Libraries" instead of running the commands.

Keep jQuery in version 3: jQuery Validation Unobtrusive 4.0.0 uses functions that were removed in jQuery 4.

---

## Tests

- coverlet.collector
- Microsoft.AspNetCore.Mvc.Testing
- Microsoft.NET.Test.Sdk
- Microsoft.Playwright
- NUnit
- NUnit.Analyzers
- NUnit3TestAdapter
