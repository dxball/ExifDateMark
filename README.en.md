# ExifDateMark – Photo Date & Time Watermark

[繁體中文](README.md)

![ExifDateMark](assets/ExifDateMark.png)

ExifDateMark is a fully offline Windows tool that reads a photo's EXIF date/time and stamps it at the bottom-right corner. It never connects to the internet or uploads photos; all processing happens locally.

- **Author**: Dxball
- **Main version**: Avalonia UI (`ExifDateMark.exe`)
- **WinForms version**: kept as a development record and reference; no longer the main release

## System requirements

- Windows 10 / 11 x64 (Windows 7 / 8.1 are not supported)
- Releases are self-contained single-file executables; no separate .NET install needed
- Building from source requires the .NET 10 SDK

## Features

- JPEG, PNG, WebP, TIFF, BMP, HEIC/HEIF input with content-based format detection
- EXIF time priority: `DateTimeOriginal` → `CreateDate` (`DateTimeDigitized`) → `ModifyDate`; photos without EXIF time are marked and skipped
- Single-photo adjustment and batch processing; preview zoom/pan, view-watermark, hold-to-compare original
- Watermark color presets plus custom text/shadow/outline colors, shadow toggle, adjustable outline width
- Output: keep original format / JPG / PNG (HEIC under keep-original automatically outputs JPG); quality 70–100
- Output location: original folder / `timestamped` subfolder / custom folder; never overwrites originals or previous outputs (collisions get `(1)`, `(2)`)
- Custom output file name format (see token table below) with live example and ⓘ help in the UI
- EXIF preservation (on by default) with GPS removal by default (including XMP location fields); ICC profile preserved
- Theme: follow system / dark / light; UI languages: Traditional Chinese (Taiwan), English, Japanese
- Progress bar, ETA, cancellation, CSV processing report, local logs (kept 30 days)

## Usage

Run `ExifDateMark.exe`, add photos or a folder (or drag and drop into the window, or onto the exe), check the preview, then press "▶ Start processing checked photos" at the bottom.

Settings live in `%AppData%\ExifDateMark\settings.json`; processing logs in `%AppData%\ExifDateMark\logs\`. If no new settings exist, they are copied (migrated) from the legacy `%AppData%\PhotoDateMark\settings.json`, which is left untouched.

## Output file name format

Default: `%name_timestamp`. Date/time tokens use the photo's EXIF time (24-hour clock); the extension is appended from the output format (`.jpg` for HEIC under keep-original), so do not include it in the format. An empty format falls back to the default; invalid file-name characters become `_`; unknown tokens are kept verbatim and flagged next to the example.

| Token | Meaning | Example |
|---|---|---|
| `%name` | Original file name without extension | `IMG_1606` |
| `%date` | Date yyyyMMdd | `20261220` |
| `%time` | Time HHmmss (24-hour) | `093538` |
| `%yyyy` / `%yy` | Year (4-digit / 2-digit) | `2026` / `26` |
| `%MM` / `%dd` | Month / day | `12` / `20` |
| `%hh` / `%mm` / `%ss` | Hour (24-hour) / minute / second | `09` / `35` / `38` |
| `%ext` | Original extension without the dot | `jpg` |
| `%no` | Sequence number in batch order, at least 2 digits (`%no3` = 3 digits) | `01` |
| `%%` | Percent sign | `%` |

Note `%MM` is month and `%mm` is minute (case matters). For example, format `%date_%time_%name_TES-0001_%no` turns `IMG_1606.jpg` (EXIF 2026/12/20 09:35:38) into `20261220_093538_IMG_1606_TES-0001_01.jpg`.

## Privacy

- Fully offline: no network access, no photo uploads, no update checks or telemetry
- GPS location is removed by default
- Local logs contain only file names, paths, results, and errors — no GPS or photo content

## Build from source

Requires the .NET 10 SDK (`global.json` pins 10.0.405 with `rollForward: latestFeature`).

```powershell
dotnet restore ExifDateMark.sln
dotnet build ExifDateMark.sln -c Release
dotnet test tests\ExifDateMark.Core.Tests\ExifDateMark.Core.Tests.csproj -c Release
dotnet run --project src\ExifDateMark.App.Avalonia -c Release
```

WinForms version (kept as record):

```powershell
dotnet run --project src\ExifDateMark.App.WinForms -c Release
```

## Publish single-file executable

```powershell
.\tools\publish-single.ps1
```

Outputs to `.Muse\publish\single\`: Avalonia `ExifDateMark.exe` (trimmed + compressed, about 34 MB) and WinForms `ExifDateMark-WinForms.exe`. Avalonia only, with an explicit version:

```powershell
.\tools\publish-single.ps1 -AvaloniaOnly -Version 0.1.0
```

First launch extracts native libraries to temp, so cold start is slower; later launches use the cache.

## Release process (GitHub Release)

Pushing a version tag triggers GitHub Actions to build, test, package the Avalonia single-file executable, and create a Release:

```powershell
git tag v0.1.0
git push origin v0.1.0
```

## Project structure

```text
src/
  ExifDateMark.Core/            Platform-independent rules, models, settings, file name format
  ExifDateMark.Imaging.Magick/  Magick.NET image processing
  ExifDateMark.App.Avalonia/    Main UI (Avalonia)
  ExifDateMark.App.WinForms/    WinForms UI (kept as record)
tests/ExifDateMark.Core.Tests/  xUnit tests
tools/publish-single.ps1         Single-file publish script
assets/                          App icon
```

## License

The license for this project has not been decided yet (pending author Dxball's choice; a `LICENSE` file will be added then).

See [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt) for third-party licenses.
