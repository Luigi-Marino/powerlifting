# Publish new training data to luigi-marino.com/powerlifting

This guide takes a new CSV export from the Five3One app and publishes the summary on the site.
Your raw training log never gets uploaded. Only a small summary file (`performance.json`) does.

- **First time:** do Part A (one-time setup), then Part B.
- **Every time after that:** Part B only, which takes about 2 minutes.

---

## Part A: One-time setup (Windows)

### A1. Install Git

1. Open PowerShell. Press the **Windows** key, type `PowerShell`, and press **Enter**.
2. Check whether Git is already installed:
   ```powershell
   git --version
   ```
   - If it prints something like `git version 2.47.0`, skip to A2.
   - If it says `git` is not recognised, run the next command.
3. Install Git:
   ```powershell
   winget install --id Git.Git -e
   ```
4. **Close PowerShell and open it again** so it picks up the new install.

### A2. Install the .NET 10 SDK

1. Check whether it's already installed:
   ```powershell
   dotnet --list-sdks
   ```
   - If one line starts with `10.`, skip to A3.
2. Otherwise install it:
   ```powershell
   winget install --id Microsoft.DotNet.SDK.10 -e
   ```
   (Or download it from https://dotnet.microsoft.com/download/dotnet/10.0 and run the installer.)
3. **Close PowerShell and open it again**, then check that `dotnet --list-sdks` shows a `10.` line.

### A3. Tell Git who you are (only if you've never used Git on this PC)

```powershell
git config --global user.name "Luigi Marino"
git config --global user.email "108744623+Luigi-Marino@users.noreply.github.com"
```

The email is GitHub's private "noreply" address, so your real email stays out of the public history.

### A4. Download the repo

1. Choose where to keep it. This example uses a `Code` folder in your user folder:
   ```powershell
   mkdir $HOME\Code -Force
   cd $HOME\Code
   ```
2. Clone it:
   ```powershell
   git clone https://github.com/Luigi-Marino/powerlifting
   ```
3. Go into it:
   ```powershell
   cd powerlifting
   ```

### A5. Check that everything works

```powershell
dotnet run --project tools/Powerlifting.Import -- --help
```

The first run takes a minute while it downloads packages. It should end by printing the usage text (`Usage: dotnet run --project tools/Powerlifting.Import -- <export.csv> [options]`).

Part A is done. You never need to repeat it on this PC.

---

## Part B: Each time you want to update the site

### B1. Export from the Five3One app

1. In the Five3One app on your phone, use its export option to create a CSV.
2. Get the file onto your PC, for example by emailing it to yourself or using OneDrive.
3. Save it in your **Downloads** folder as `export.csv`.
   If it has a different name, use that name in the commands below.

### B2. Open PowerShell in the repo

```powershell
cd $HOME\Code\powerlifting
```

### B3. Get the latest version of the repo

```powershell
git pull
```

### B4. Preview what will be published (nothing is written yet)

Replace `93` with your current bodyweight in kg:

```powershell
dotnet run --project tools/Powerlifting.Import -- "$HOME\Downloads\export.csv" --bodyweight 93 --dry-run
```

Check the output:
- It lists how many squat, bench and deadlift sets it found.
- `Not counted` lists anything it skipped, such as Military Press. That's expected.
- It shows each lift's best e1RM, plus your total and scores if all three lifts are present.

If something looks wrong, stop here. See **Troubleshooting** below.

### B5. Write the summary

Run the same command **without** `--dry-run`:

```powershell
dotnet run --project tools/Powerlifting.Import -- "$HOME\Downloads\export.csv" --bodyweight 93
```

It ends with `Wrote ...\src\Powerlifting.Web\wwwroot\data\performance.json`.

### B6. Publish it

```powershell
git add src/Powerlifting.Web/wwwroot/data/performance.json
git commit -m "Update numbers"
git push
```

The first time you push, a browser window may ask you to sign in to GitHub. Sign in, and Git remembers it.

### B7. Check that it's live

1. Open https://github.com/Luigi-Marino/powerlifting/actions. The newest run, "Test and deploy", should turn green within about 2 minutes.
2. Open https://luigi-marino.com/powerlifting/ and refresh.
   The page works offline, so it can show the previous version for one extra refresh. If it does, refresh again.

You're done.

---

## Options

| Option | What it does |
|---|---|
| `--bodyweight 93` | Adds bodyweight, DOTS, IPF GL and Wilks. **Leave it out** to keep bodyweight and scores off the page. |
| `--dry-run` | Shows the result without writing anything. |
| `--max-reps 8` | Leaves out sets above 8 reps when estimating your max (default 10). Lower it if AMRAP sets inflate your numbers. |
| `--sex female` | Only matters for the scores. The default is male. |

---

## Troubleshooting

| Problem | Fix |
|---|---|
| `File not found` | Check the file name and folder. Run `dir $HOME\Downloads\*.csv` to list your CSVs. |
| `git` or `dotnet` "is not recognised" | Close and reopen PowerShell. If that doesn't help, repeat step A1 or A2. |
| `No competition lifts found` | The export has no completed squat, bench or deadlift workouts yet. |
| `git push` is rejected | Run `git pull`, then `git push` again. |
| The Actions run is red | Open it to see which step failed, then share the link in the project thread. |
| You want to remove your numbers from the site | Run `git rm src/Powerlifting.Web/wwwroot/data/performance.json`, then `git commit -m "Hide numbers"` and `git push`. |

## The shortcut

If you don't want to do any of this, upload the export in the project thread and Claude will run the import and publish it for you.
