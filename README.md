# Platform

**My powerlifting numbers, plus the free calculators I use, in a Blazor WebAssembly app that runs offline.**

Live: **[luigi-marino.com/powerlifting](https://luigi-marino.com/powerlifting/)**

![My numbers](docs/dashboard.png)

## What it does

| Page | What you get |
|---|---|
| **My numbers** | My current squat, bench and deadlift, and total, plus DOTS / IPF GL / Wilks when a bodyweight is set. |
| **e1RM** | Estimate a one-rep max from any set and RPE (with Epley and Brzycki for comparison). Work out today's weight from a target reps @ RPE, rounded to loadable plates. Full RPE chart. |
| **Scores** | DOTS, IPF GL (raw or equipped, full power or bench only) and Wilks from a bodyweight and total. |
| **Plates** | What goes on each side of the bar, drawn to scale in competition colours, using the plates you actually own. |

The calculators work in kg or lb, need no account, and send nothing anywhere. The app installs as a PWA and works offline.

## Updating my numbers

My numbers live in [`my-lifts.json`](my-lifts.json):

```json
{
  "unit": "kg",
  "squat": 180,
  "bench": 120,
  "deadlift": 200,
  "bodyweight": null
}
```

1. Open **[edit my-lifts.json](https://github.com/Luigi-Marino/powerlifting/edit/main/my-lifts.json)** (works on a phone).
2. Change the numbers, then press **Commit changes**.
3. The site updates about two minutes later.

Setting `bodyweight` to a number adds DOTS, IPF GL and Wilks to the page; `null` hides them. The "Updated" date on the page is the date the file last changed. If the file isn't valid, the deploy stops with a clear error and the live site keeps the old numbers.

## How it's built

```
my-lifts.json             My current numbers (edited by hand)
src/
  Powerlifting.Core/      Pure C# domain library: no UI, no I/O
    OneRepMax.cs          RPE-chart e1RM, Epley, Brzycki, target weights
    Scores.cs             DOTS, Wilks, IPF GL (2020 coefficients)
    PlateLoader.cs        Plate maths against a real plate inventory
  Powerlifting.Web/       Blazor WebAssembly front end
    Components/           SVG barbell diagram
    Pages/                My numbers, e1RM, Scores, Plates
tests/
  Powerlifting.Core.Tests xUnit tests for every formula and edge case
```

Some decisions worth calling out:

- **The maths lives in a plain class library**, so it's unit tested without a browser.
- **Weights are stored in kilograms.** Pounds are a display concern, so switching units never rounds anything.
- **The plate loader works in thousandths of a unit**, so 1.25 kg and 0.25 kg change plates sum exactly.
- **The RPE model treats RPE as reps in reserve**: 5 reps @ RPE 8 is read as 7 reps to failure on the RPE chart, and half steps are interpolated.
- **No JavaScript framework and no chart library.** The barbell is hand-drawn SVG in Razor.

## Run it locally

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet test                                # run the unit tests
dotnet run --project src/Powerlifting.Web  # site at the URL it prints (My numbers needs the deploy step)
```

## Deployment

On every push to `main`, [GitHub Actions](.github/workflows/deploy.yml) checks `my-lifts.json`, runs the tests, publishes the app, sets its base path to `/powerlifting/`, and deploys it to GitHub Pages.

## Formula sources

- **DOTS**: the 2019 formula used by many federations and by OpenPowerlifting.
- **IPF GL**: IPF "Goodlift" points, 2020 coefficients.
- **Wilks**: the original Robert Wilks formula.
- **RPE chart**: the widely used RTS-style percentage chart.

These are estimates for planning training, not a substitute for a coach.

## Licence

[MIT](LICENSE)
