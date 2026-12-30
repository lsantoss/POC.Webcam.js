<div align="center">

  # POC.Webcam.js

  An example of an ASP.NET Core MVC application that uses WebcamJS to take a picture with the webcam, edit it in the browser and save it with the data of a person.

  [![Build & Test](https://img.shields.io/github/actions/workflow/status/lsantoss/POC.Webcam.js/build_and_test.yml?branch=main&label=build%20%26%20test&logo=github&logoColor=white)](https://github.com/lsantoss/POC.Webcam.js/actions/workflows/build_and_test.yml)
  ![.NET](https://img.shields.io/badge/.NET-11-512BD4?logo=dotnet&logoColor=white)
  ![Language](https://img.shields.io/badge/language-C%23-239120?logo=csharp&logoColor=white)
  ![Type](https://img.shields.io/badge/type-Web%20Application-lightgrey)
  ![License](https://img.shields.io/badge/license-MIT-green)
</div>

---

## About

`POC.Webcam.js` is a proof of concept of **photos taken with the webcam** in ASP.NET Core MVC. The picture is taken and edited in the browser, and is sent to the server in Base64 with the other fields of the form.

The registration of persons, which can be inserted, listed and deleted, demonstrates how to:

- Take a picture with the webcam, or choose a PNG or JPEG file from the device
- Rotate the photo, change its brightness and convert it to black and white before saving
- Validate the same rules in the browser and in the server
- Display all the validation messages together, without moving the form

Browsers only allow the webcam on HTTPS or `localhost`. The persons are kept in memory, so they are lost when the application stops.

**References:**

- Library used to access the webcam: [WebcamJS](https://github.com/jhuckaby/webcamjs)
- Access to the webcam in the browser: [MediaDevices.getUserMedia()](https://developer.mozilla.org/docs/Web/API/MediaDevices/getUserMedia)
- Edition of the photo: [Canvas API](https://developer.mozilla.org/docs/Web/API/Canvas_API)
- Validation in ASP.NET Core: [Model validation](https://learn.microsoft.com/aspnet/core/mvc/models/validation)

---

## Documentation

### Getting Started

How to run the published image or the source code, and how to run the tests: [Getting Started](docs/guides/getting-started.md)

### Dependencies

Full list of dependencies, and how to update the front-end libraries: [Dependencies](docs/guides/dependencies.md)
