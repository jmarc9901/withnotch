using WithNotch.Core.Utilities;

namespace WithNotch.Core.Tests;

public class FormattersTests
{
    [Fact]
    public void Bytes_HandlesUnitsAndNegativeValues()
    {
        Assert.Equal("0 B", Fmt.Bytes(-5));
        Assert.Equal("0 B", Fmt.Bytes(0));
        Assert.Equal("512 B", Fmt.Bytes(512));
        Assert.Equal("1 KB", Fmt.Bytes(1024));
        Assert.EndsWith("MB", Fmt.Bytes(5 * 1024 * 1024));
        Assert.EndsWith("GB", Fmt.Bytes(3L * 1024 * 1024 * 1024));
    }

    [Fact]
    public void Rate_And_Percent_AreReadable()
    {
        Assert.Equal("0 B/s", Fmt.Rate(-10));
        Assert.Equal("1 KB/s", Fmt.Rate(1024));
        Assert.Equal("55%", Fmt.Percent(55.4));
        Assert.Equal("100%", Fmt.Percent(140));
        Assert.Equal("0%", Fmt.Percent(-1));
    }

    [Fact]
    public void Clock_FormatsMinutesAndHours()
    {
        Assert.Equal("00:00", Fmt.Clock(TimeSpan.FromSeconds(-2)));
        Assert.Equal("00:05", Fmt.Clock(TimeSpan.FromSeconds(5)));
        Assert.Equal("01:05", Fmt.Clock(TimeSpan.FromSeconds(65)));
        Assert.Equal("1:01:01", Fmt.Clock(TimeSpan.FromSeconds(3661)));
        Assert.Equal("25:00:00", Fmt.Clock(TimeSpan.FromHours(25)));
        Assert.Equal("01:00", Fmt.Clock(60));
    }

    [Fact]
    public void ShortDuration_And_Uptime_UseHumanUnits()
    {
        Assert.Equal("< 1 min", Fmt.ShortDuration(TimeSpan.FromSeconds(20)));
        Assert.Equal("5 min", Fmt.ShortDuration(TimeSpan.FromMinutes(5.4)));
        Assert.Contains("1 h", Fmt.ShortDuration(TimeSpan.FromMinutes(90)));
        Assert.Contains("1 d", Fmt.ShortDuration(TimeSpan.FromHours(26)));

        Assert.Equal("42 min", Fmt.Uptime(TimeSpan.FromMinutes(42)));
        Assert.Equal("2 h 3 min", Fmt.Uptime(TimeSpan.FromMinutes(123)));
        Assert.Equal("3 d 4 h", Fmt.Uptime(TimeSpan.FromHours(76)));
    }

    [Fact]
    public void TextHelpers_TruncateAndFlatten()
    {
        Assert.Equal(string.Empty, Fmt.Truncate(null!, 10));
        Assert.Equal(string.Empty, Fmt.Truncate("hello", 0));
        Assert.Equal("hello", Fmt.Truncate("hello", 10));
        Assert.Equal("abcd…", Fmt.Truncate("abcdef", 5));
        Assert.Equal("a b c", Fmt.OneLine("a\r\n b\tc\n"));
    }

    [Fact]
    public void AppName_CleansExecutableNames()
    {
        Assert.Equal("Aplicación", Fmt.AppName(null));
        Assert.Equal("Aplicación", Fmt.AppName("   "));
        Assert.Equal("Chrome", Fmt.AppName("chrome.exe"));
        Assert.Equal("Edge", Fmt.AppName("msedge"));
        Assert.Equal("Spotify", Fmt.AppName("Spotify!App"));
        Assert.Equal("My App", Fmt.AppName(@"C:\Program Files\My App.exe"));
        Assert.Equal("My app", Fmt.AppName("my_app"));
    }

    [Fact]
    public void RelativeTime_ChangesWithAge()
    {
        Assert.Equal("ahora", Fmt.RelativeTime(DateTimeOffset.Now.AddSeconds(-10)));
        Assert.Equal("hace 5 min", Fmt.RelativeTime(DateTimeOffset.Now.AddMinutes(-5)));
        Assert.Equal("hace 3 h", Fmt.RelativeTime(DateTimeOffset.Now.AddHours(-3)));
    }
}

public class HistoryBufferTests
{
    [Fact]
    public void Snapshot_ReturnsChronologicalWindow()
    {
        var buffer = new HistoryBuffer(3);
        buffer.Add(1);
        buffer.Add(2);
        buffer.Add(3);
        buffer.Add(4);

        Assert.Equal(3, buffer.Capacity);
        Assert.Equal(3, buffer.Count);
        Assert.Equal(new[] { 2d, 3, 4 }, buffer.Snapshot());
    }

    [Fact]
    public void NonFiniteValues_AreStoredAsZero()
    {
        var buffer = new HistoryBuffer(4);
        buffer.Add(double.NaN);
        buffer.Add(double.PositiveInfinity);

        Assert.Equal(new[] { 0d, 0 }, buffer.Snapshot());
    }

    [Fact]
    public void Clear_EmptiesTheBuffer()
    {
        var buffer = new HistoryBuffer(2);
        buffer.Add(7);
        buffer.Clear();

        Assert.Equal(0, buffer.Count);
        Assert.Empty(buffer.Snapshot());
    }

    [Fact]
    public void InvalidCapacity_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new HistoryBuffer(0));
    }
}

public class DownloadHeuristicsTests
{
    [Theory]
    [InlineData("file.crdownload", true)]
    [InlineData("file.part", true)]
    [InlineData("file.opdownload", true)]
    [InlineData("file.!ut", true)]
    [InlineData("file.tmp", true)]
    [InlineData("file.zip", false)]
    [InlineData("", false)]
    public void IsPartialFile_DetectsTemporaryExtensions(string path, bool expected)
    {
        Assert.Equal(expected, DownloadHeuristics.IsPartialFile(path));
    }

    [Fact]
    public void CleanFileName_RemovesPartialExtension()
    {
        Assert.Equal("video", DownloadHeuristics.CleanFileName("video.crdownload"));
        Assert.Equal("video.mkv", DownloadHeuristics.CleanFileName("video.mkv.part"));
        Assert.Equal("video.mkv", DownloadHeuristics.CleanFileName("video.mkv"));
        Assert.Equal("Descarga", DownloadHeuristics.CleanFileName("  "));
    }

    [Fact]
    public void PartialKind_MapsKnownBrowsers()
    {
        Assert.Equal("Chrome / Edge", DownloadHeuristics.PartialKind("a.crdownload"));
        Assert.Equal("Firefox", DownloadHeuristics.PartialKind("a.part"));
        Assert.Equal("Opera", DownloadHeuristics.PartialKind("a.opdownload"));
        Assert.Equal("uTorrent", DownloadHeuristics.PartialKind("a.!ut"));
        Assert.Equal("Navegador", DownloadHeuristics.PartialKind("a.zip"));
    }
}
