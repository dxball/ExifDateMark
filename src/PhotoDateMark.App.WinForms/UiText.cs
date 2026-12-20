namespace PhotoDateMark.App.WinForms;

internal static class UiText
{
    public const string TraditionalChineseTaiwan = "zh-TW";
    public const string EnglishUnitedStates = "en-US";
    public const string JapaneseJapan = "ja-JP";

    private static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Translations =
        new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
        {
            ["zh-TW"] = new Dictionary<string, string>
            {
                ["AddPhotos"] = "加入照片",
                ["AddFolder"] = "加入資料夾",
                ["RemoveSelected"] = "移除選取",
                ["ClearList"] = "清除清單",
                ["IncludeSubfolders"] = "包含子資料夾",
                ["All"] = "全部",
                ["Processable"] = "可處理",
                ["Completed"] = "已完成",
                ["Skipped"] = "已跳過",
                ["Failed"] = "失敗",
                ["SelectProcessable"] = "全選可處理",
                ["SelectNone"] = "全部取消",
                ["Invert"] = "反選",
                ["File"] = "檔案",
                ["Format"] = "格式",
                ["Dimensions"] = "尺寸",
                ["ExifTime"] = "EXIF 時間",
                ["Source"] = "來源",
                ["Status"] = "狀態",
                ["FitWindow"] = "符合視窗",
                ["ViewWatermark"] = "檢視浮水印",
                ["HoldToCompare"] = "按住原圖對照",
                ["Filter"] = "篩選",
                ["SectionWatermarkStyle"] = "浮水印樣式",
                ["SectionOutput"] = "輸出",
                ["SectionAdvancedPrivacy"] = "進階與隱私",
                ["WatermarkColors"] = "浮水印顏色",
                ["CustomColors"] = "自訂顏色",
                ["Shadow"] = "陰影",
                ["Outline"] = "外框 %",
                ["OutputFormat"] = "輸出格式",
                ["KeepOriginalFormat"] = "保持原格式",
                ["OutputLocation"] = "輸出位置",
                ["OriginalFolder"] = "原資料夾",
                ["TimestampedSubfolder"] = "timestamped 子資料夾",
                ["CustomFolder"] = "自選資料夾",
                ["Quality"] = "品質",
                ["PreserveExif"] = "保留 EXIF",
                ["RemoveGps"] = "移除 GPS",
                ["ProcessCurrentPhoto"] = "處理目前照片",
                ["ProcessCheckedPhotos"] = "▶ 開始處理勾選照片",
                ["Cancel"] = "取消",
                ["RetryFailed"] = "重試失敗",
                ["ExportReport"] = "匯出報告",
                ["Language"] = "語言",
                ["FollowWindows"] = "跟隨 Windows",
                ["Theme"] = "主題",
                ["ThemeSystem"] = "跟隨系統",
                ["ThemeDark"] = "深色",
                ["ThemeLight"] = "淺色",
                ["Custom"] = "自訂",
                ["WhiteTextBlackShadow"] = "白字／黑影",
                ["BlackTextWhiteShadow"] = "黑字／白影",
                ["YellowTextBlackShadow"] = "黃字／黑影",
                ["OrangeTextBlackShadow"] = "橘字／黑影",
                ["RedTextWhiteShadow"] = "紅字／白影",
                ["OpenOriginalFolder"] = "開啟原圖所在資料夾",
                ["CopyFullPath"] = "複製完整路徑",
                ["RescanExif"] = "重新掃描 EXIF",
                ["OpenOutputLocation"] = "開啟輸出檔案位置",
                ["RemoveFromList"] = "從清單移除",
                ["SetOutputFileTimeToCaptureTime"] = "輸出檔案時間設為拍攝時間",
                ["OpenOutputFolder"] = "開啟輸出資料夾",
                ["About"] = "關於",
                ["Version"] = "版本",
                ["OfflineExplanation"] = "PhotoDateMark 完全離線處理照片，不會連網或上傳照片。",
                ["ThirdPartyLicenses"] = "第三方授權",
                ["OpenSettingsFolder"] = "開啟設定資料夾",
                ["OpenLogsFolder"] = "開啟記錄資料夾",
                ["CopyDiagnostics"] = "複製診斷資訊",
                ["Close"] = "關閉",
                ["OutputFileNameFormat"] = "輸出檔名格式",
                ["FileNameExample"] = "範例",
                ["FileNameFormatEmptyFallback"] = "空白將使用預設 %name_timestamp",
                ["FileNameFormatUnknownTokens"] = "未知代碼",
                ["FileNameFormatHelp"] = "可用代碼（日期時間取自 EXIF）：\n%name　原檔名（不含副檔名）\n%date　日期 yyyyMMdd\n%time　時間 HHmmss（24 小時制）\n%yyyy　年（4 位）　%yy　年（2 位）\n%MM　月　%dd　日\n%hh　時（24 小時制）　%mm　分　%ss　秒\n※ %MM 是月、%mm 是分，大小寫不同\n%no　流水號（至少 2 位，如 01）；%no3 為 3 位（如 001）\n%ext　原副檔名（不含點）\n%%　百分號 %\n副檔名依輸出格式自動加上，不用寫在格式裡。\n預設：%name_timestamp\n範例：%date_%time_%name_%no → 20261220_093538_IMG_1606_01.jpg",
            },
            ["en-US"] = new Dictionary<string, string>
            {
                ["AddPhotos"] = "Add photos",
                ["AddFolder"] = "Add folder",
                ["RemoveSelected"] = "Remove selected",
                ["ClearList"] = "Clear list",
                ["IncludeSubfolders"] = "Include subfolders",
                ["All"] = "All",
                ["Processable"] = "Processable",
                ["Completed"] = "Completed",
                ["Skipped"] = "Skipped",
                ["Failed"] = "Failed",
                ["SelectProcessable"] = "Select processable",
                ["SelectNone"] = "Select none",
                ["Invert"] = "Invert",
                ["File"] = "File",
                ["Format"] = "Format",
                ["Dimensions"] = "Dimensions",
                ["ExifTime"] = "EXIF time",
                ["Source"] = "Source",
                ["Status"] = "Status",
                ["FitWindow"] = "Fit window",
                ["ViewWatermark"] = "View watermark",
                ["HoldToCompare"] = "Hold to compare",
                ["Filter"] = "Filter",
                ["SectionWatermarkStyle"] = "Watermark style",
                ["SectionOutput"] = "Output",
                ["SectionAdvancedPrivacy"] = "Advanced & privacy",
                ["WatermarkColors"] = "Watermark colors",
                ["CustomColors"] = "Custom colors",
                ["Shadow"] = "Shadow",
                ["Outline"] = "Outline %",
                ["OutputFormat"] = "Output format",
                ["KeepOriginalFormat"] = "Keep original format",
                ["OutputLocation"] = "Output location",
                ["OriginalFolder"] = "Original folder",
                ["TimestampedSubfolder"] = "timestamped subfolder",
                ["CustomFolder"] = "Custom folder",
                ["Quality"] = "Quality",
                ["PreserveExif"] = "Preserve EXIF",
                ["RemoveGps"] = "Remove GPS",
                ["ProcessCurrentPhoto"] = "Process current photo",
                ["ProcessCheckedPhotos"] = "▶ Start processing checked photos",
                ["Cancel"] = "Cancel",
                ["RetryFailed"] = "Retry failed",
                ["ExportReport"] = "Export report",
                ["Language"] = "Language",
                ["FollowWindows"] = "Follow Windows",
                ["Theme"] = "Theme",
                ["ThemeSystem"] = "System",
                ["ThemeDark"] = "Dark",
                ["ThemeLight"] = "Light",
                ["Custom"] = "Custom",
                ["WhiteTextBlackShadow"] = "White text / black shadow",
                ["BlackTextWhiteShadow"] = "Black text / white shadow",
                ["YellowTextBlackShadow"] = "Yellow text / black shadow",
                ["OrangeTextBlackShadow"] = "Orange text / black shadow",
                ["RedTextWhiteShadow"] = "Red text / white shadow",
                ["OpenOriginalFolder"] = "Open original folder",
                ["CopyFullPath"] = "Copy full path",
                ["RescanExif"] = "Rescan EXIF",
                ["OpenOutputLocation"] = "Open output location",
                ["RemoveFromList"] = "Remove from list",
                ["SetOutputFileTimeToCaptureTime"] = "Set output file time to capture time",
                ["OpenOutputFolder"] = "Open output folder",
                ["About"] = "About",
                ["Version"] = "Version",
                ["OfflineExplanation"] = "PhotoDateMark processes photos fully offline. It does not connect to the internet or upload photos.",
                ["ThirdPartyLicenses"] = "Third-party licenses",
                ["OpenSettingsFolder"] = "Open settings folder",
                ["OpenLogsFolder"] = "Open logs folder",
                ["CopyDiagnostics"] = "Copy diagnostics",
                ["Close"] = "Close",
                ["OutputFileNameFormat"] = "Output file name format",
                ["FileNameExample"] = "Example",
                ["FileNameFormatEmptyFallback"] = "Empty uses the default %name_timestamp",
                ["FileNameFormatUnknownTokens"] = "Unknown tokens",
                ["FileNameFormatHelp"] = "Tokens (date/time come from EXIF):\n%name　original file name (no extension)\n%date　date yyyyMMdd\n%time　time HHmmss (24-hour)\n%yyyy　year (4 digits)　%yy　year (2 digits)\n%MM　month　%dd　day\n%hh　hour (24-hour)　%mm　minute　%ss　second\nNote: %MM is month, %mm is minute (case matters)\n%no　sequence number (at least 2 digits, e.g. 01); %no3 = 3 digits (e.g. 001)\n%ext　original extension (no dot)\n%%　percent sign %\nThe extension is added automatically from the output format; do not include it.\nDefault: %name_timestamp\nExample: %date_%time_%name_%no → 20261220_093538_IMG_1606_01.jpg",
            },
            ["ja-JP"] = new Dictionary<string, string>
            {
                ["AddPhotos"] = "写真を追加",
                ["AddFolder"] = "フォルダーを追加",
                ["RemoveSelected"] = "選択を削除",
                ["ClearList"] = "リストをクリア",
                ["IncludeSubfolders"] = "サブフォルダーを含む",
                ["All"] = "すべて",
                ["Processable"] = "処理可能",
                ["Completed"] = "完了",
                ["Skipped"] = "スキップ",
                ["Failed"] = "失敗",
                ["SelectProcessable"] = "処理可能をすべて選択",
                ["SelectNone"] = "すべて解除",
                ["Invert"] = "選択を反転",
                ["File"] = "ファイル",
                ["Format"] = "形式",
                ["Dimensions"] = "サイズ",
                ["ExifTime"] = "EXIF 日時",
                ["Source"] = "ソース",
                ["Status"] = "状態",
                ["FitWindow"] = "ウィンドウに合わせる",
                ["ViewWatermark"] = "透かしを表示",
                ["HoldToCompare"] = "長押しで元画像と比較",
                ["Filter"] = "フィルター",
                ["SectionWatermarkStyle"] = "透かしスタイル",
                ["SectionOutput"] = "出力",
                ["SectionAdvancedPrivacy"] = "詳細とプライバシー",
                ["WatermarkColors"] = "透かしの色",
                ["CustomColors"] = "カスタム色",
                ["Shadow"] = "影",
                ["Outline"] = "輪郭 %",
                ["OutputFormat"] = "出力形式",
                ["KeepOriginalFormat"] = "元の形式を維持",
                ["OutputLocation"] = "出力先",
                ["OriginalFolder"] = "元のフォルダー",
                ["TimestampedSubfolder"] = "timestamped サブフォルダー",
                ["CustomFolder"] = "カスタムフォルダー",
                ["Quality"] = "品質",
                ["PreserveExif"] = "EXIF を保持",
                ["RemoveGps"] = "GPS を削除",
                ["ProcessCurrentPhoto"] = "現在の写真を処理",
                ["ProcessCheckedPhotos"] = "▶ チェックした写真の処理を開始",
                ["Cancel"] = "キャンセル",
                ["RetryFailed"] = "失敗を再試行",
                ["ExportReport"] = "レポートを出力",
                ["Language"] = "言語",
                ["FollowWindows"] = "Windows に従う",
                ["Theme"] = "テーマ",
                ["ThemeSystem"] = "システム",
                ["ThemeDark"] = "ダーク",
                ["ThemeLight"] = "ライト",
                ["Custom"] = "カスタム",
                ["WhiteTextBlackShadow"] = "白文字／黒い影",
                ["BlackTextWhiteShadow"] = "黒文字／白い影",
                ["YellowTextBlackShadow"] = "黄文字／黒い影",
                ["OrangeTextBlackShadow"] = "オレンジ文字／黒い影",
                ["RedTextWhiteShadow"] = "赤文字／白い影",
                ["OpenOriginalFolder"] = "元のフォルダーを開く",
                ["CopyFullPath"] = "フルパスをコピー",
                ["RescanExif"] = "EXIF を再スキャン",
                ["OpenOutputLocation"] = "出力先を開く",
                ["RemoveFromList"] = "リストから削除",
                ["SetOutputFileTimeToCaptureTime"] = "出力ファイル日時を撮影日時に設定",
                ["OpenOutputFolder"] = "出力フォルダーを開く",
                ["About"] = "このアプリについて",
                ["Version"] = "バージョン",
                ["OfflineExplanation"] = "PhotoDateMark は写真を完全にオフラインで処理します。インターネット接続や写真のアップロードは行いません。",
                ["ThirdPartyLicenses"] = "サードパーティライセンス",
                ["OpenSettingsFolder"] = "設定フォルダーを開く",
                ["OpenLogsFolder"] = "ログフォルダーを開く",
                ["CopyDiagnostics"] = "診断情報をコピー",
                ["Close"] = "閉じる",
                ["OutputFileNameFormat"] = "出力ファイル名形式",
                ["FileNameExample"] = "例",
                ["FileNameFormatEmptyFallback"] = "空欄の場合は既定の %name_timestamp を使用",
                ["FileNameFormatUnknownTokens"] = "不明なコード",
                ["FileNameFormatHelp"] = "コード（日時は EXIF から取得）：\n%name　元のファイル名（拡張子なし）\n%date　日付 yyyyMMdd\n%time　時刻 HHmmss（24時間）\n%yyyy　年（4桁）　%yy　年（2桁）\n%MM　月　%dd　日\n%hh　時（24時間）　%mm　分　%ss　秒\n※ %MM は月、%mm は分（大文字・小文字が異なります）\n%no　連番（2桁以上、例 01）；%no3 は3桁（例 001）\n%ext　元の拡張子（ドットなし）\n%%　パーセント %\n拡張子は出力形式に応じて自動で付くため、形式に書く必要はありません。\n既定：%name_timestamp\n例：%date_%time_%name_%no → 20261220_093538_IMG_1606_01.jpg",
            },
        };

    public static string NormalizeLanguageCode(string? languageCode)
    {
        if (string.IsNullOrWhiteSpace(languageCode))
        {
            return EnglishUnitedStates;
        }

        if (Translations.ContainsKey(languageCode))
        {
            return Translations.Keys.First(key =>
                string.Equals(key, languageCode, StringComparison.OrdinalIgnoreCase));
        }

        var language = languageCode.Split('-')[0];
        return language.ToLowerInvariant() switch
        {
            "zh" => TraditionalChineseTaiwan,
            "ja" => JapaneseJapan,
            _ => EnglishUnitedStates,
        };
    }

    public static string Get(string key, string languageCode) =>
        Translations[NormalizeLanguageCode(languageCode)].TryGetValue(key, out var value) ? value : key;

    public static string Translate(string text, string languageCode)
    {
        var target = Translations[NormalizeLanguageCode(languageCode)];
        foreach (var dictionary in Translations.Values)
        {
            foreach (var pair in dictionary)
            {
                if (pair.Value == text && target.TryGetValue(pair.Key, out var translated))
                {
                    return translated;
                }
            }
        }

        return text;
    }
}
