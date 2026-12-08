# Platform

**A powerlifting training companion that runs in your browser, works offline and keeps your data on your device.**

Live: **[luigi-marino.com/powerlifting](https://www.luigi-marino.com/powerlifting/)**

![Dashboard](docs/dashboard.png)

## What it does

| Page | What you get |
|---|---|
| **Dashboard** | Best estimated max for squat, bench and deadlift, your estimated total, DOTS / IPF GL / Wilks, and an e1RM trend chart. |
| **e1RM** | Estimate a one-rep max from any set and RPE (with Epley and Brzycki for comparison). Work out today's weight from a target reps @ RPE, rounded to loadable plates. Full RPE chart. |
| **Scores** | DOTS, IPF GL (raw or equipped, full power or bench only) and Wilks from your bodyweight and total. |
| **Plates** | What goes on each side of the bar, drawn to scale in competition colours. Set your bar, collars and the plates you actually own. |
| **Log** | Log top sets, see rep PRs and trends, and export to JSON or CSV (or import a JSON backup). |

Everything works in kg or lb. There's no account and no server: the log lives in your browser's local storage, and the app installs as a PWA and runs offline.

## How it's built

```
src/
  Powerlifting.Core/      Pure C# domain library: no UI, no I/O
    OneRepMax.cs          RPE-chart e1RM, Epley, Brzycki, target weights
    Scores.cs             DOTS, Wilks, IPF GL (2020 coefficients)
    PlateLoader.cs        Plate maths against a real plate inventory
    TrainingLog.cs        Rep PRs, best sets, totals, trends, CSV export
  Powerlifting.Web/       Blazor WebAssembly front end
    Services/AppState.cs  Profile and log, persisted to localStorage
    Components/           SVG trend chart and barbell diagram (no chart library)
    Pages/                Dashboard, e1RM, Scores, Plates, Log
tests/
  Powerlifting.Core.Tests xUnit tests for every formula and edge case
```

Some decisions worth calling out:

- **The maths lives in a plain class library**, so it's unit tested without a browser and could back a CLI or an API later.
- **Weights are always stored in kilograms.** Pounds are a display concern, so switching units never rounds your history.
- **The plate loader works in thousandths of a unit**, so 1.25 kg and 0.25 kg change plates sum exactly instead of drifting with floating-point error.
- **The e1RM model treats RPE as reps in reserve**: 5 reps @ RPE 8 is read as 7 reps to failure on the RPE chart, and half steps are interpolated.
- **CSV export neutralises spreadsheet formulas** in notes, so a note starting with `=` can't run in Excel.
- **No JavaScript framework and no chart library.** Charts and the barbell are hand-drawn SVG in Razor.

## Run it locally

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet test                      # run the unit tests
dotnet run --project src/Powerlifting.Web
```

## Deployment

On every push to `main`, [GitHub Actions](.github/workflows/deploy.yml) runs the tests, publishes the app, sets its base path to `/powerlifting/`, and deploys it to GitHub Pages.

## Formula sources

- **DOTS**: the 2019 formula used by many federations and by OpenPowerlifting.
- **IPF GL**: IPF "Goodlift" points, 2020 coefficients.
- **Wilks**: the original Robert Wilks formula.
- **RPE chart**: the widely used RTS-style percentage chart.

These are estimates for planning training, not a substitute for a coach.

## Licence

[MIT](LICENSE)
