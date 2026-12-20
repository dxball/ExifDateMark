# ExifDateMark－照片日期時間浮水印

[English](README.en.md)

![ExifDateMark](assets/ExifDateMark.png)

ExifDateMark 是完全離線的 Windows 工具：讀取照片的 EXIF 日期時間，在照片右下角加上日期時間浮水印。不連網、不上傳照片，處理都在本機完成。

- **作者**：Dxball
- **主要版本**：Avalonia UI（`ExifDateMark.exe`）
- **WinForms 版**：保留作為開發記錄與對照，不再是主要發佈版本

## 系統需求

- Windows 10 / 11 x64（不支援 Windows 7 / 8.1）
- 發佈版為 self-contained 單一執行檔，不需另外安裝 .NET
- 從原始碼建置需要 .NET 10 SDK

## 功能

- 支援 JPEG、PNG、WebP、TIFF、BMP、HEIC/HEIF，依檔案內容自動辨識實際格式
- EXIF 時間優先順序：`DateTimeOriginal` → `CreateDate`（`DateTimeDigitized`）→ `ModifyDate`；無 EXIF 時間的照片會標記並略過
- 單張調整與批次處理，預覽可縮放、平移、檢視浮水印、按住對照原圖
- 浮水印顏色預設組合與自訂文字／陰影／外框顏色，陰影開關、外框寬度可調
- 輸出格式：保持原格式／JPG／PNG（HEIC 保持原格式時自動輸出 JPG）；品質 70–100
- 輸出位置：原資料夾／`timestamped` 子資料夾／自訂資料夾；永不覆寫原圖或既有輸出，同名自動加 `(1)`、`(2)`
- 自訂輸出檔名格式（見下方代碼表），介面有即時範例與 ⓘ 說明
- 保留 EXIF（預設開啟）並預設移除 GPS（含 XMP 位置欄位）；保留 ICC profile
- 主題：跟隨系統／深色／淺色；介面語言：繁體中文（台灣）、English、日本語
- 進度條、ETA、取消、處理報告 CSV 匯出、本機記錄（保留 30 天）

## 使用方式

執行 `ExifDateMark.exe`，加入照片或資料夾（或直接拖放進視窗、拖到 exe 上），確認預覽後按底部「▶ 開始處理勾選照片」。

設定儲存在 `%AppData%\ExifDateMark\settings.json`，處理記錄在 `%AppData%\ExifDateMark\logs\`。若新設定不存在，會自動從舊版 `%AppData%\PhotoDateMark\settings.json` 複製遷移（舊檔保留不刪）。

## 輸出檔名格式

預設 `%name_timestamp`。日期時間取自照片 EXIF 時間（24 小時制），副檔名依輸出格式自動加上（HEIC 保持原格式時為 `.jpg`），不用寫在格式裡。空白格式使用預設值；不合法的檔名字元會換成 `_`；未知代碼原樣保留並在範例旁提示。

| 代碼 | 意義 | 範例 |
|---|---|---|
| `%name` | 原檔名（不含副檔名） | `IMG_1606` |
| `%date` | 日期 yyyyMMdd | `20261220` |
| `%time` | 時間 HHmmss（24 小時制） | `093538` |
| `%yyyy` / `%yy` | 年（4 位／2 位） | `2026` / `26` |
| `%MM` / `%dd` | 月／日 | `12` / `20` |
| `%hh` / `%mm` / `%ss` | 時（24 小時制）／分／秒 | `09` / `35` / `38` |
| `%ext` | 原副檔名（不含點） | `jpg` |
| `%no` | 流水號，依批次順序、至少 2 位（`%no3` 為 3 位） | `01` |
| `%%` | 百分號 | `%` |

注意 `%MM` 是月、`%mm` 是分，大小寫不同。例如格式 `%date_%time_%name_TES-0001_%no` 處理 `IMG_1606.jpg`（EXIF 2026/12/20 09:35:38）輸出 `20261220_093538_IMG_1606_TES-0001_01.jpg`。

## 隱私

- 完全離線：不連網、不上傳照片、沒有更新檢查或遙測
- 預設移除 GPS 位置資訊
- 本機記錄只含檔名、路徑、處理結果與錯誤，不含 GPS 或照片內容

## 從原始碼建置

需求：.NET 10 SDK（`global.json` 指定 10.0.405，`rollForward: latestFeature`）。

```powershell
dotnet restore ExifDateMark.sln
dotnet build ExifDateMark.sln -c Release
dotnet test tests\ExifDateMark.Core.Tests\ExifDateMark.Core.Tests.csproj -c Release
dotnet run --project src\ExifDateMark.App.Avalonia -c Release
```

WinForms 版（記錄用途）：

```powershell
dotnet run --project src\ExifDateMark.App.WinForms -c Release
```

## 打包單一執行檔

```powershell
.\tools\publish-single.ps1
```

輸出到 `.Muse\publish\single\`：Avalonia 版 `ExifDateMark.exe`（trimming + 壓縮，約 34 MB）與 WinForms 版 `ExifDateMark-WinForms.exe`。只打包 Avalonia 版並指定版本：

```powershell
.\tools\publish-single.ps1 -AvaloniaOnly -Version 0.1.0
```

第一次啟動會解壓 native 函式庫到 temp，冷啟動較慢，之後有快取。

## 發佈流程（GitHub Release）

推送版本 tag 後，GitHub Actions 會自動建置、測試、打包 Avalonia 單一執行檔並建立 Release：

```powershell
git tag v0.1.0
git push origin v0.1.0
```

## 專案結構

```text
src/
  ExifDateMark.Core/            平台無關的規則、模型、設定、檔名格式
  ExifDateMark.Imaging.Magick/  Magick.NET 影像處理
  ExifDateMark.App.Avalonia/    主要 UI（Avalonia）
  ExifDateMark.App.WinForms/    WinForms UI（保留記錄）
tests/ExifDateMark.Core.Tests/  xUnit 測試
tools/publish-single.ps1         單一執行檔打包腳本
assets/                          app icon
```

## 授權

本專案採用 [MIT 授權](LICENSE)，Copyright (c) 2026 Dxball。

第三方元件授權見 [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt)。
