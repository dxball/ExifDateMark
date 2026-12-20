using ExifDateMark.Core;
using Xunit;

namespace ExifDateMark.Core.Tests;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _testRoot = Path.Combine(
        AppContext.BaseDirectory,
        "test-data",
        Guid.NewGuid().ToString("N"));

    public SettingsStoreTests()
    {
        Directory.CreateDirectory(_testRoot);
    }

    [Fact]
    public void Load_ReturnsDefaultsWhenFileDoesNotExist()
    {
        var store = new SettingsStore(Path.Combine(_testRoot, "settings.json"));

        var result = store.Load();

        Assert.False(result.RecoveredFromCorruption);
        Assert.Equal(AppSettings.Default, result.Settings);
    }

    [Fact]
    public void Load_MigratesLegacySettingsWhenNewFileMissing()
    {
        var legacyPath = Path.Combine(_testRoot, "PhotoDateMark", "settings.json");
        var newPath = Path.Combine(_testRoot, "ExifDateMark", "settings.json");
        new SettingsStore(legacyPath).Save(AppSettings.Default with { Quality = 88 });

        var result = new SettingsStore(newPath, legacyPath).Load();

        Assert.Equal(88, result.Settings.Quality);
        Assert.True(File.Exists(newPath));
        Assert.True(File.Exists(legacyPath));
    }

    [Fact]
    public void Load_DoesNotOverwriteExistingSettingsWithLegacy()
    {
        var legacyPath = Path.Combine(_testRoot, "PhotoDateMark", "settings.json");
        var newPath = Path.Combine(_testRoot, "ExifDateMark", "settings.json");
        new SettingsStore(legacyPath).Save(AppSettings.Default with { Quality = 88 });
        new SettingsStore(newPath).Save(AppSettings.Default with { Quality = 77 });

        var result = new SettingsStore(newPath, legacyPath).Load();

        Assert.Equal(77, result.Settings.Quality);
    }

    [Fact]
    public void SaveAndLoad_RoundTripsSettings()
    {
        var path = Path.Combine(_testRoot, "nested", "settings.json");
        var store = new SettingsStore(path);
        var settings = AppSettings.Default with
        {
            TextColor = "#FF8C00",
            ShadowColor = "#102030",
            OutlineColor = "#405060",
            ColorPresetIndex = 5,
            OutputFormat = OutputFormat.Png,
            OutputLocationMode = OutputLocationMode.CustomFolder,
            CustomOutputFolder = @"D:\Output",
            Quality = 88,
            PreserveExif = false,
            RemoveGps = false,
            IncludeSubfolders = true,
            WindowLeft = 100,
            WindowTop = 80,
            WindowWidth = 1400,
            WindowHeight = 900,
            WindowMaximized = true,
            SplitterRatio = 0.46,
            ThemePreference = ThemePreference.Dark,
        };

        store.Save(settings);
        var result = store.Load();

        Assert.False(result.RecoveredFromCorruption);
        Assert.Equal(settings, result.Settings);
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(path)!, "*.tmp"));
    }

    [Fact]
    public void Load_OldSettingsWithoutOutlineColorDefaultsOutlineToShadow()
    {
        var path = Path.Combine(_testRoot, "settings.json");
        File.WriteAllText(path, """{"version":1,"textColor":"#FFFFFF","shadowColor":"#123456"}""");
        var result = new SettingsStore(path).Load();
        Assert.Equal("#123456", result.Settings.OutlineColor);
        Assert.Equal(result.Settings.Colors.Shadow, result.Settings.Colors.OutlineColor);
    }

    [Fact]
    public void Load_OldSettingsWithoutThemeDefaultsToSystem()
    {
        var path = Path.Combine(_testRoot, "settings.json");
        File.WriteAllText(path, """{"version":1,"language":"zh-TW"}""");
        var result = new SettingsStore(path).Load();
        Assert.Equal(ThemePreference.System, result.Settings.ThemePreference);
    }

    [Fact]
    public void Load_NormalizesInvalidThemePreference()
    {
        var path = Path.Combine(_testRoot, "settings.json");
        File.WriteAllText(path, """{"version":1,"themePreference":99}""");
        var result = new SettingsStore(path).Load();
        Assert.Equal(ThemePreference.System, result.Settings.ThemePreference);
    }

    [Fact]
    public void Load_BacksUpCorruptSettingsAndReturnsDefaults()
    {
        var path = Path.Combine(_testRoot, "settings.json");
        File.WriteAllText(path, "{not-json");
        var store = new SettingsStore(path);

        var result = store.Load();

        Assert.True(result.RecoveredFromCorruption);
        Assert.Equal(AppSettings.Default, result.Settings);
        Assert.NotNull(result.BackupPath);
        Assert.True(File.Exists(result.BackupPath));
        Assert.Equal("{not-json", File.ReadAllText(result.BackupPath));
    }

    [Fact]
    public void Load_NormalizesInvalidValues()
    {
        var path = Path.Combine(_testRoot, "settings.json");
        File.WriteAllText(
            path,
            """
            {
              "version": 1,
              "textColor": "invalid",
              "shadowColor": "#000000",
              "colorPresetIndex": 99,
              "quality": 500,
              "windowWidth": 10,
              "windowHeight": 10,
              "splitterRatio": 0.99
            }
            """);

        var result = new SettingsStore(path).Load();

        Assert.Equal("#FFFFFF", result.Settings.TextColor);
        Assert.Equal(0, result.Settings.ColorPresetIndex);
        Assert.Equal(100, result.Settings.Quality);
        Assert.Equal(1100, result.Settings.WindowWidth);
        Assert.Equal(700, result.Settings.WindowHeight);
        Assert.Equal(0.75, result.Settings.SplitterRatio);
    }

    public void Dispose()
    {
        if (Directory.Exists(_testRoot))
        {
            Directory.Delete(_testRoot, recursive: true);
        }
    }
}
