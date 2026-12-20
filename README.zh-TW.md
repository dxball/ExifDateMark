# PhotoDateMark－照片日期時間浮水印

PhotoDateMark 是完全離線的 Windows 工具：讀取照片 EXIF 日期時間，並在照片右下角加上日期時間浮水印。不會連網，也不會上傳照片。

## 功能

- 支援 JPEG、PNG、WebP、TIFF、BMP、HEIC/HEIF（自動辨識實際格式）
- EXIF 時間優先順序：DateTimeOriginal → CreateDate → ModifyDate
- 單張調整與批次處理、預覽縮放／平移／原圖對照
- 浮水印顏色預設與自訂、陰影開關、外框粗細
- 輸出保持原格式／JPG／PNG，HEIC 自動輸出 JPG
- 保留 EXIF（預設移除 GPS）、ICC profile 保留
- 繁體中文／English／日本語介面

## 使用

執行 `PhotoDateMark.exe`，加入照片或資料夾（或拖放），確認預覽後按「處理勾選照片」。輸出檔名預設加上 `_timestamp`，不會覆寫原圖（同名時自動加 `(1)`、`(2)`）。

設定儲存在 `%AppData%\PhotoDateMark\settings.json`，處理記錄在 `%AppData%\PhotoDateMark\logs\`（保留 30 天）。

第三方授權見 `THIRD-PARTY-NOTICES.txt`。

## 輸出檔名格式

設定區的「輸出檔名格式」可自訂，預設 `%name_timestamp`。日期時間取自照片的 EXIF 時間（24 小時制），副檔名依輸出格式自動加上（HEIC 保持原格式時為 `.jpg`）。空白格式會使用預設值；不合法的檔名字元會換成 `_`；未知代碼會原樣保留並在範例旁提示。

| 代碼 | 意義 | 範例 |
|---|---|---|
| `%name` | 原檔名（不含副檔名） | `IMG_1606` |
| `%date` | 日期 yyyyMMdd | `20261220` |
| `%time` | 時間 HHmmss（24 小時） | `093538` |
| `%yyyy` / `%yy` | 年（4 位／2 位） | `2026` / `26` |
| `%MM` / `%dd` | 月／日 | `12` / `20` |
| `%hh` / `%mm` / `%ss` | 時（24 小時）／分／秒 | `09` / `35` / `38` |
| `%ext` | 原副檔名（不含點） | `jpg` |
| `%no` | 流水號，依處理順序、至少 2 位（`%no3` 為 3 位） | `01` |
| `%%` | 百分號 | `%` |

例如格式 `%date_%time_%name_TES-0001_%no` 處理 `IMG_1606.jpg`（EXIF 2026/12/20 09:35:38）輸出 `20261220_093538_IMG_1606_TES-0001_01.jpg`。
