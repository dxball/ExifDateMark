# PhotoDateMark – Photo Date & Time Watermark

PhotoDateMark is a fully offline Windows tool that reads a photo's EXIF date/time and stamps it at the bottom-right corner. It never connects to the internet or uploads photos.

## Features

- JPEG, PNG, WebP, TIFF, BMP, HEIC/HEIF input with content-based format detection
- EXIF time priority: DateTimeOriginal → CreateDate → ModifyDate
- Single-photo adjustment and batch processing; preview zoom/pan/original comparison
- Watermark color presets and custom colors, shadow toggle, outline width
- Keep-original / JPG / PNG output; HEIC automatically outputs JPG
- EXIF preservation with GPS removal by default; ICC profile preserved
- Traditional Chinese / English / Japanese UI

## Usage

Run `PhotoDateMark.exe`, add photos or a folder (or drag and drop), check the preview, then process the checked photos. Outputs get a `_timestamp` suffix by default and never overwrite originals (collisions get `(1)`, `(2)`, …).

Settings live in `%AppData%\PhotoDateMark\settings.json`; processing logs in `%AppData%\PhotoDateMark\logs\` (kept 30 days).

See `THIRD-PARTY-NOTICES.txt` for third-party licenses.

## Output file name format

The "Output file name format" setting is customizable; the default is `%name_timestamp`. Date/time tokens use the photo's EXIF time (24-hour clock), and the extension is appended from the output format (`.jpg` for HEIC under keep-original). An empty format falls back to the default; invalid file-name characters become `_`; unknown tokens are kept verbatim and flagged next to the example.

| Token | Meaning | Example |
|---|---|---|
| `%name` | Original file name without extension | `IMG_1606` |
| `%date` | Date yyyyMMdd | `20261220` |
| `%time` | Time HHmmss (24-hour) | `093538` |
| `%yyyy` / `%yy` | Year (4-digit / 2-digit) | `2026` / `26` |
| `%MM` / `%dd` | Month / day | `12` / `20` |
| `%hh` / `%mm` / `%ss` | Hour (24-hour) / minute / second | `09` / `35` / `38` |
| `%ext` | Original extension without the dot | `jpg` |
| `%no` | Sequence number in processing order, at least 2 digits (`%no3` = 3 digits) | `01` |
| `%%` | Percent sign | `%` |

For example, format `%date_%time_%name_TES-0001_%no` turns `IMG_1606.jpg` (EXIF 2026/12/20 09:35:38) into `20261220_093538_IMG_1606_TES-0001_01.jpg`.
