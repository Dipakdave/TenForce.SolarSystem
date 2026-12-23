# TenForce Solar System

A .NET console application that reads planets and moons from the
[Solar System OpenData API](https://api.le-systeme-solaire.net/en/) and shows, on screen and in CSV files:

1. The average moon gravity per planet (supplied list, now with real values)
2. All moons and their mass (existing list)
3. All planets and the moons that belong to them (existing list)
4. **All planets with at least one moon, and the average temperature of their moons** (the extension)

## Technology

C# on .NET 9, Newtonsoft.Json, Microsoft.Extensions.Logging, `IHttpClientFactory`, xUnit.

## Getting started

### 1. Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- A free API key from https://api.le-systeme-solaire.net/generatekey.html

No database is needed.

### 2. Provide your API key

Use **one** of the following. If both are set, the environment variable wins.

**Environment variable** (PowerShell, current window):

```powershell
$env:SOLAR_SYSTEM_API_KEY = "<your-api-key>"
```

On bash or zsh: `export SOLAR_SYSTEM_API_KEY="<your-api-key>"`

**.NET user secrets** (stored in your user profile, outside the repository):

```powershell
dotnet user-secrets set "SOLAR_SYSTEM_API_KEY" "<your-api-key>" --project TenForce.SolarSystem
```

The key is sent as `Authorization: Bearer <key>` on every request. It is never logged or written to the output files.

### 3. Build, test, run

From the repository root:

```powershell
dotnet restore
dotnet build --no-restore
dotnet test --no-build
dotnet run --project TenForce.SolarSystem
```

The tests use canned HTTP responses, so they need neither a key nor an internet connection.

## Output

The lists are printed to the console. CSV files are written to a `FileOutput` folder in the current working directory:

| File | Content |
|---|---|
| `AllPlanetsAndTheirMoons.csv` | Planets and their moons, one row per moon |
| `AllMoonsAndTheirMass.csv` | All moons with mass value and exponent |
| `AllPlanetsAndTheirAverageMoonTemperature.csv` | Planets with moons: moon count, moons with data, average temperature |
| `AllPlanetsAndTheirAverageMoonGravity.csv` | Planets with moons: moon count, moons with data, average gravity |

## API endpoints used

A run makes two requests to `GET /rest/bodies`:

| Purpose | Filter | Fields used |
|---|---|---|
| Planets | `isPlanet,neq,false` | `id`, `semimajorAxis`, `moons` |
| Moons | `bodyType,eq,Moon` | `id`, `mass`, `avgTemp`, `gravity`, `aroundPlanet` |

> **Why most or all averages show `N/A`:** at the time of writing (December 2026) the API returns `avgTemp: 0`
> for all 479 moons, so it holds no measured moon temperatures. `N/A` with `0` moons with data is the correct
> result for this dataset. Averages appear as soon as the API provides values; the calculation itself is covered by the tests.

## How the average temperature is calculated

- **Source:** the `avgTemp` field of each moon, documented by the API as mean temperature in Kelvin. The planet's own temperature is not used.
- **Rule:** sum of the valid temperatures of the planet's moons, divided by the number of moons that have a valid temperature.
- **Missing data:** a value that is absent, `null`, or `0` K or lower is unknown. It is left out of both the sum and the count.
- **No data at all:** if a planet has moons but none has a valid temperature, the average is shown as `N/A`, never as `0`.
- **No moons:** the planet is not part of the list.
- **Coverage:** the `Moons With Data` column shows how many moons the average is based on.

Example: moons at 100 K, 200 K and unknown give an average of 150.00 K, based on 2 of 3 moons.

## Design decisions

### Domain model changes

- `Moon.AverageTemperature` (`double?`) holds the measurement. It is nullable because "not measured" and a real value must stay distinguishable.
- `Planet.AverageMoonTemperature` (`double?`) is derived from the planet's own moons, which is where that knowledge already lives. `null` means unavailable; turning it into `N/A` is left to the output layer.
- `MoonDto` gained `avgTemp` and `aroundPlanet` to read the value and the parent relationship.
- `Planet.AverageMoonGravity` was a placeholder returning `0` in the supplied code. It now follows the same rule as the temperature: `Moon.Gravity` (`double?`) is left empty when the API sends `0` or less, and a planet without any gravity data shows `N/A`. The API only has gravity for 44 of the 479 moons, so the `Moons With Data` column matters here too.

### API interface changes

- Authentication is a `DelegatingHandler` on the existing typed client, so every request carries the key and the data services do not need to know about it.
- The original code made one request per moon and loaded the planets twice. Moons are now loaded in bulk and joined in memory, so a run needs two requests.
- The services are asynchronous and accept a `CancellationToken`.
- API failures are raised with a specific message instead of being returned as an empty list, so a rejected key is not reported as "no planets found".
- Timeouts, `408`, `429`, `5xx` and network failures are retried twice. Other errors are not retried.

### Separation of responsibilities

| Concern | Location |
|---|---|
| Data access | `HttpClientService`, `PlanetService`, `MoonService`, `Domain/Services/Http` |
| Data objects | `Domain/DataTransferObjects`, `Domain/Objects` |
| Data handling | `SolarSystemDataProcessor` |
| Output | `ScreenOutputService`, `FileOutputService` |
| Orchestration and progress messages | `SolarSystemReportGenerator` (started by `Program`) |

### Changes to the supplied setup

- Created a new solution (`TenForce.SolarSystem.sln`) with a C# console project, as described in the exercise, and moved the supplied code into it. Tests are in a separate xUnit project.

- Fixed a compile error in `Program.cs` (doubled quotes in an interpolated string).
- Retargeted from `net5.0`, which is out of support, to `net9.0`.
- Replaced the static log4net logger with `ILogger` from `Microsoft.Extensions.Logging`, injected through the constructors like every other dependency. Warnings and failures go to the console, and the log4net package, which has published vulnerabilities, is gone.
- Corrected the moon filter. The supplied `aroundPlanet,gt,null` is evaluated by the API as a string comparison,
  which returned 336 of 479 moons and left out all moons of Jupiter, Mars and Neptune.
- Corrected the field name `semiMajorAxis` to `semimajorAxis`. The API is case sensitive here, so the axis was always shown as `0`.

## Optional configuration

| Environment variable | Default | Meaning |
|---|---|---|
| `SolarSystemApi__BaseAddress` | `https://api.le-systeme-solaire.net` | API host. HTTPS is required, except on localhost. |
| `SolarSystemApi__TimeoutSeconds` | `30` | Timeout per attempt, 1 to 600 seconds. |
