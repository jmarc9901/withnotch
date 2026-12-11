namespace WithNotch.Core.Models;

/// <summary>Instantánea inmutable del reproductor activo (SMTC).</summary>
public sealed record MediaInfo(
    string Title,
    string Artist,
    string Album,
    string SourceApp,
    bool IsPlaying,
    bool CanNext,
    bool CanPrevious,
    bool CanSeek,
    TimeSpan Position,
    TimeSpan Duration,
    byte[]? Artwork)
{
    public static MediaInfo Empty { get; } = new(
        string.Empty, string.Empty, string.Empty, string.Empty,
        false, false, false, false, TimeSpan.Zero, TimeSpan.Zero, null);

    public bool HasMedia => !string.IsNullOrWhiteSpace(Title);

    public double Progress => Duration > TimeSpan.Zero
        ? Math.Clamp(Position.TotalSeconds / Duration.TotalSeconds, 0, 1)
        : 0;
}
