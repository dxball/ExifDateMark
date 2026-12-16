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

Run `PhotoDateMark.exe`, add photos or a folder (or drag and drop), check the preview, then process the checked photos. Outputs get a `_timestamp` suffix and never overwrite originals.

Settings live in `%AppData%\PhotoDateMark\settings.json`; processing logs in `%AppData%\PhotoDateMark\logs\` (kept 30 days).

See `THIRD-PARTY-NOTICES.txt` for third-party licenses.
