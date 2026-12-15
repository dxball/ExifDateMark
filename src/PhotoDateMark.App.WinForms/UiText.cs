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
                ["ProcessCheckedPhotos"] = "處理勾選照片",
                ["Cancel"] = "取消",
                ["RetryFailed"] = "重試失敗",
                ["ExportReport"] = "匯出報告",
                ["Language"] = "語言",
                ["FollowWindows"] = "跟隨 Windows",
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
                ["ProcessCheckedPhotos"] = "Process checked photos",
                ["Cancel"] = "Cancel",
                ["RetryFailed"] = "Retry failed",
                ["ExportReport"] = "Export report",
                ["Language"] = "Language",
                ["FollowWindows"] = "Follow Windows",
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
                ["ProcessCheckedPhotos"] = "チェックした写真を処理",
                ["Cancel"] = "キャンセル",
                ["RetryFailed"] = "失敗を再試行",
                ["ExportReport"] = "レポートを出力",
                ["Language"] = "言語",
                ["FollowWindows"] = "Windows に従う",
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
