using System.Text.Json;
using System.Text.Json.Serialization;

namespace ExifDateMark.Core;

/// <summary>UI theme choice; System follows the operating system.</summary>
public enum ThemePreference
{
    System,
    Dark,
    Light,
}

public sealed record AppSettings
{
    public int Version { get; init; } = 1;
    public string TextColor { get; init; } = "#FFFFFF";
    public string ShadowColor { get; init; } = "#000000";
    // Null in settings files written before outline color was editable;
    // Normalize defaults it to the saved shadow color.
    public string? OutlineColor { get; init; }
    public int ColorPresetIndex { get; init; }
    public OutputFormat OutputFormat { get; init; } = OutputFormat.KeepOriginal;
    public OutputLocationMode OutputLocationMode { get; init; } = OutputLocationMode.OriginalFolder;
    public string? CustomOutputFolder { get; init; }
    public string? LastImportFolder { get; init; }
    public int Quality { get; init; } = 95;
    public bool PreserveExif { get; init; } = true;
    public bool RemoveGps { get; init; } = true;
    public bool IncludeSubfolders { get; init; }
    public string Language { get; init; } = "FollowWindows";
    // Missing in settings files written before theme selection; the
    // initializer supplies the follow-system default.
    public ThemePreference ThemePreference { get; init; } = ThemePreference.System;
    public bool IncludeShadow { get; init; } = true;
    public double OutlineWidthPercent { get; init; } = 4.5;
    public bool SetOutputFileTimeToExifTime { get; init; }
    // Missing in settings files written before custom file name formats;
    // the initializer supplies the legacy default.
    public string OutputFileNameFormat { get; init; } = OutputFileNameFormatter.DefaultFormat;
    public int? WindowLeft { get; init; }
    public int? WindowTop { get; init; }
    public int WindowWidth { get; init; } = 1280;
    public int WindowHeight { get; init; } = 800;
    public bool WindowMaximized { get; init; }
    public double SplitterRatio { get; init; } = 0.58;
    public int[] ListColumnWidths { get; init; } = [];

    public static AppSettings Default { get; } = new();

    public WatermarkColors Colors =>
        new(
            RgbColor.FromHex(TextColor),
            RgbColor.FromHex(ShadowColor),
            RgbColor.FromHex(OutlineColor ?? ShadowColor));

    public AppSettings Normalize()
    {
        var shadowColor = NormalizeColor(ShadowColor, "#000000");
        return this with
        {
            Version = 1,
            TextColor = NormalizeColor(TextColor, "#FFFFFF"),
            ShadowColor = shadowColor,
            OutlineColor = NormalizeColor(OutlineColor, shadowColor),
            ColorPresetIndex = ColorPresetIndex is >= 0 and <= 5 ? ColorPresetIndex : 0,
            Quality = Math.Clamp(Quality, 70, 100),
            WindowWidth = Math.Max(1100, WindowWidth),
            WindowHeight = Math.Max(700, WindowHeight),
            Language = Language switch { "TraditionalChinese" => "zh-TW", "English" => "en-US", "zh-TW" or "en-US" or "ja-JP" => Language, _ => "FollowWindows" },
            ThemePreference = Enum.IsDefined(ThemePreference) ? ThemePreference : ThemePreference.System,
            OutlineWidthPercent = double.IsFinite(OutlineWidthPercent) ? Math.Clamp(OutlineWidthPercent, 0, 12) : 4.5,
            ListColumnWidths = (ListColumnWidths ?? []).Select(width => Math.Clamp(width, 40, 600)).ToArray(),
            SplitterRatio = double.IsFinite(SplitterRatio) ? Math.Clamp(SplitterRatio, 0.3, 0.75) : 0.58,
            // Null only from an explicit JSON null; empty is kept so the UI
            // can warn and fall back instead of silently rewriting user input.
            OutputFileNameFormat = OutputFileNameFormat is null
                ? OutputFileNameFormatter.DefaultFormat
                : OutputFileNameFormat.Length > 200
                    ? OutputFileNameFormat[..200]
                    : OutputFileNameFormat,
        };
    }

    private static string NormalizeColor(string? value, string fallback)
    {
        try
        {
            return string.IsNullOrWhiteSpace(value) ? fallback : RgbColor.FromHex(value).ToHex();
        }
        catch
        {
            return fallback;
        }
    }
}

public sealed record SettingsLoadResult(
    AppSettings Settings,
    bool RecoveredFromCorruption = false,
    string? BackupPath = null);

public sealed class SettingsStore
{

    private readonly string _path;
    private readonly string? _legacyPath;

    public SettingsStore(string path, string? legacyPath = null)
    {
        _path = Path.GetFullPath(path);
        _legacyPath = legacyPath is null ? null : Path.GetFullPath(legacyPath);
    }

    public SettingsLoadResult Load()
    {
        if (!File.Exists(_path))
        {
            // Migrate settings from the pre-rename PhotoDateMark folder:
            // copy (never move) so the old file stays untouched.
            if (_legacyPath is not null && File.Exists(_legacyPath))
            {
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                    File.Copy(_legacyPath, _path, overwrite: false);
                }
                catch
                {
                    return new SettingsLoadResult(AppSettings.Default);
                }
            }
            else
            {
                return new SettingsLoadResult(AppSettings.Default);
            }
        }

        try
        {
            var json = File.ReadAllText(_path);
            var settings = JsonSerializer.Deserialize(json, AppSettingsJsonContext.Default.AppSettings)
                ?? throw new JsonException("Settings JSON was empty.");
            return new SettingsLoadResult(settings.Normalize());
        }
        catch
        {
            var backupPath = CreateBackupPath();
            File.Copy(_path, backupPath, overwrite: false);
            return new SettingsLoadResult(AppSettings.Default, true, backupPath);
        }
    }

    public void Save(AppSettings settings)
    {
        var directory = Path.GetDirectoryName(_path)
            ?? throw new InvalidOperationException("Settings path has no directory.");
        Directory.CreateDirectory(directory);

        var tempPath = Path.Combine(directory, $".settings.{Guid.NewGuid():N}.tmp");
        try
        {
            var json = JsonSerializer.Serialize(settings.Normalize(), AppSettingsJsonContext.Default.AppSettings);
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, _path, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }

    private string CreateBackupPath()
    {
        var directory = Path.GetDirectoryName(_path)!;
        var fileName = Path.GetFileNameWithoutExtension(_path);
        var extension = Path.GetExtension(_path);
        var timestamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        var candidate = Path.Combine(directory, $"{fileName}.corrupt-{timestamp}{extension}.bak");
        for (var index = 1; File.Exists(candidate); index++)
        {
            candidate = Path.Combine(directory, $"{fileName}.corrupt-{timestamp}-{index}{extension}.bak");
        }

        return candidate;
    }
}

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    WriteIndented = true,
    Converters = [typeof(JsonStringEnumConverter<OutputFormat>), typeof(JsonStringEnumConverter<OutputLocationMode>), typeof(JsonStringEnumConverter<ThemePreference>)])]
[JsonSerializable(typeof(AppSettings))]
internal sealed partial class AppSettingsJsonContext : JsonSerializerContext
{
}
