# Platform

**My powerlifting numbers, plus the free calculators I use, in a Blazor WebAssembly app that runs offline.**

Live: **[luigi-marino.com/powerlifting](https://luigi-marino.com/powerlifting/)**

![Dashboard (sample data)](docs/dashboard.png)

_Screenshot uses made-up sample data._

## What it does

| Page | What you get |
|---|---|
| **My numbers** | My current best estimated max for squat, bench and deadlift, total, DOTS / IPF GL / Wilks, rep PRs, recent PRs and an e1RM trend. Built from my training log, which itself is never published. |
| **e1RM** | Estimate a one-rep max from any set and RPE (with Epley and Brzycki for comparison). Work out today's weight from a target reps @ RPE, rounded to loadable plates. Full RPE chart. |
| **Scores** | DOTS, IPF GL (raw or equipped, full power or bench only) and Wilks from a bodyweight and total. |
| **Plates** | What goes on each side of the bar, drawn to scale in competition colours, using the plates you actually own. |

The calculators work in kg or lb, need no account, and send nothing anywhere. The app installs as a PWA and works offline.

## How my numbers get published

I log training in a 5/3/1 app on my phone and export a CSV now and then. The raw log stays private:

```
export.csv ──► tools/Powerlifting.Import ──► wwwroot/data/performance.json ──► git push ──► site rebuilds
 (private,        (runs on my PC)              (summary only: bests, PRs,
  git-ignored)                                   weekly trend, total)
```

```bash
dotnet run --project tools/Powerlifting.Import -- ~/Downloads/export.csv --bodyweight 93 --dry-run   # preview
dotnet run --project tools/Powerlifting.Import -- ~/Downloads/export.csv --bodyweight 93             # write
git add src/Powerlifting.Web/wwwroot/data/performance.json && git commit -m "Update numbers" && git push
```

Step-by-step guide: [docs/publish-training-data.md](docs/publish-training-data.md).

The importer reads the **Five3One** app's export directly: one row per workout, with sets across the row and the unit taken from the file's preamble. Notes and ratings are ignored, and unfinished workouts are skipped. For other apps, it finds columns by header name (date, exercise, weight, reps, optional RPE and unit), counts only the competition lifts (front squats, RDLs and other variations are skipped and listed), and converts pounds to kilograms.

## How it's built

```
src/
  Powerlifting.Core/       Pure C# domain library: no UI, no I/O
    OneRepMax.cs           RPE-chart e1RM, Epley, Brzycki, target weights
    Scores.cs              DOTS, Wilks, IPF GL (2020 coefficients)
    PlateLoader.cs         Plate maths against a real plate inventory
    Csv.cs, LogImporter.cs CSV import: Five3One exports, plus header-driven import for other apps
    Performance.cs         Log → public summary: bests, rep PRs, PR history, trend
  Powerlifting.Web/        Blazor WebAssembly front end
    Components/            SVG trend chart and barbell diagram (no chart library)
    Pages/                 My numbers, e1RM, Scores, Plates
tools/
  Powerlifting.Import/     Command line: CSV export → performance.json
tests/
  Powerlifting.Core.Tests  xUnit tests for every formula, the importer and the summary
```

Some decisions worth calling out:

- **The maths lives in a plain class library**, so it's unit tested without a browser and shared by the website and the importer.
- **Only a summary is published.** The site never sees individual sessions or notes, only what the summary needs.
- **e1RM ignores sets over 10 reps by default**, because high-rep AMRAP sets overestimate a single. Sets with no RPE count as RPE 10, so in a 5/3/1 log the estimate comes from the AMRAP sets.
- **The trend shows the best e1RM over a 3-week window**, which is one 5/3/1 cycle, because 5s, 3s and 1s weeks swing a lot on their own.
- **Weights are always stored in kilograms.** Pounds are a display concern.
- **The plate loader works in thousandths of a unit**, so 1.25 kg and 0.25 kg change plates sum exactly.
- **No JavaScript framework and no chart library.** Charts and the barbell are hand-drawn SVG in Razor.

## Run it locally

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet test                                # run the unit tests
dotnet run --project src/Powerlifting.Web  # site at the URL it prints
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
