using WithNotch.Core.Models;

namespace WithNotch.Core.Tests;

public class AppSettingsTests
{
    [Fact]
    public void Normalize_ClampsAndFillsDefaults()
    {
        var settings = new AppSettings
        {
            Accent = "  ",
            GlassOpacity = 0.1,
            ApiPort = 1,
            ApiToken = "  ",
            CrosshairSize = 1,
            CrosshairGap = 99,
            CrosshairThickness = 20,
            CrosshairColor = " ",
            SpotlightRadius = 1,
            SpotlightDim = 9,
            PomodoroFocusMinutes = 0,
            PomodoroBreakMinutes = 99,
            PomodoroLongBreakMinutes = 0,
            PomodoroSessionsBeforeLongBreak = 1,
            ClipboardLimit = 1
        };

        settings.Normalize();

        Assert.Equal(AppSettings.CurrentSchemaVersion, settings.SchemaVersion);
        Assert.Equal("Aurora", settings.Accent);
        Assert.Equal(0.55, settings.GlassOpacity, 3);
        Assert.Equal(1024, settings.ApiPort);
        Assert.Null(settings.ApiToken);
        Assert.Equal(4, settings.CrosshairSize);
        Assert.Equal(20, settings.CrosshairGap);
        Assert.Equal(6, settings.CrosshairThickness);
        Assert.Equal("#8CF7C6", settings.CrosshairColor);
        Assert.Equal(80, settings.SpotlightRadius);
        Assert.Equal(0.85, settings.SpotlightDim, 3);
        Assert.Equal(1, settings.PomodoroFocusMinutes);
        Assert.Equal(60, settings.PomodoroBreakMinutes);
        Assert.Equal(1, settings.PomodoroLongBreakMinutes);
        Assert.Equal(2, settings.PomodoroSessionsBeforeLongBreak);
        Assert.Equal(5, settings.ClipboardLimit);
    }

    [Fact]
    public void Normalize_TrimsTokenAndKeepsValidValues()
    {
        var settings = new AppSettings
        {
            Accent = " Neon ",
            ApiToken = " secreto ",
            GlassOpacity = 0.97
        };

        settings.Normalize();

        Assert.Equal("Neon", settings.Accent);
        Assert.Equal("secreto", settings.ApiToken);
        Assert.Equal(0.97, settings.GlassOpacity, 3);
    }

    [Fact]
    public void Clone_IsIndependent()
    {
        var settings = new AppSettings { Accent = "Neon" };
        var clone = settings.Clone();
        clone.Accent = "Aurora";

        Assert.Equal("Neon", settings.Accent);
        Assert.Equal("Aurora", clone.Accent);
    }
}

public class NoteTests
{
    [Fact]
    public void DisplayTitle_PreviewAndTouchWork()
    {
        var note = new Note();

        Assert.Equal("Nota sin título", note.DisplayTitle);
        Assert.Equal("Escribe algo…", note.Preview);

        note.Title = "Ideas";
        note.Content = "primera línea\nsegunda línea";

        Assert.Equal("Ideas", note.DisplayTitle);
        Assert.Equal("primera línea segunda línea", note.Preview);

        var before = note.UpdatedAt;
        note.Touch();
        Assert.True(note.UpdatedAt >= before);
    }

    [Fact]
    public void Preview_TruncatesLongContent()
    {
        var note = new Note { Content = new string('x', 120) };

        Assert.Equal(71, note.Preview.Length);
        Assert.EndsWith("…", note.Preview);
    }
}
