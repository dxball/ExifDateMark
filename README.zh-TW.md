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

執行 `PhotoDateMark.exe`，加入照片或資料夾（或拖放），確認預覽後按「處理勾選照片」。輸出檔名會加上 `_timestamp`，不會覆寫原圖。

設定儲存在 `%AppData%\PhotoDateMark\settings.json`，處理記錄在 `%AppData%\PhotoDateMark\logs\`（保留 30 天）。

第三方授權見 `THIRD-PARTY-NOTICES.txt`。
