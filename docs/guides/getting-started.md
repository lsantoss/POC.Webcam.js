# Getting Started

This guide walks you through running `POC.Webcam.js` and its tests.

The browser asks for permission to use the webcam in the "Insert person" page. Without a webcam, choose a local photo.

---

## Published image

Only requires Docker. Opens at http://localhost:5000:

```powershell
docker run --rm --pull always -p 5000:8080 ghcr.io/lsantoss/poc-webcam-js
```

---

## Release file

Requires the [ASP.NET Core Runtime 11](https://dotnet.microsoft.com/download/dotnet/11.0), already included in the .NET 11 SDK.

**1.** Download `POC.Webcam.js-{version}.zip` from the [latest release](https://github.com/lsantoss/POC.Webcam.js/releases/latest) and extract it.

**2.** Run in the extracted folder. Opens at http://localhost:5000:

```powershell
dotnet POC.Webcam.js.dll
```

---

## Source code

### Prerequisites

- .NET 11 SDK
- Visual Studio or VS Code
- Docker, only for the `Docker` option
- Container Tools extension (`ms-azuretools.vscode-containers`), only for the `Docker` option in VS Code

### First run on a new machine

#### Windows

Trust the HTTPS development certificate and create the folder that Docker reads it from:

```powershell
dotnet dev-certs https --trust
New-Item -ItemType Directory -Force "$env:APPDATA\ASP.NET\Https"
```

#### Linux

Trust the HTTPS development certificate and create the folder that Docker reads it from. Depending on the distribution, the browser may still display a warning:

```bash
dotnet dev-certs https --trust
mkdir -p ~/.aspnet/https
```

### Running

Select one of the options in Visual Studio or VS Code. Both open at https://localhost:5001:

- Project: runs on the local machine
- Docker: runs in a container and requires Docker to be running

---

## Testing

**1.** Build the solution and install the browser used by the E2E tests, once per machine and again when the `Microsoft.Playwright` package is updated:

```powershell
dotnet build
powershell -ExecutionPolicy Bypass -File test/Test.E2E/bin/Debug/net11.0/playwright.ps1 install --only-shell chromium
```

On Linux, which has no `powershell`, replace the second command with the installer used by the script. It also installs the packages that the browser needs:

```bash
cd test/Test.E2E/bin/Debug/net11.0/.playwright
./node/linux-x64/node package/cli.js install --with-deps --only-shell chromium
cd -
```

**2.** Run the unit, integration and E2E tests:

```powershell
dotnet test
```
