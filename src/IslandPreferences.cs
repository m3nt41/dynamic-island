using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace Cortex;

public enum IslandContent
{
    Hour,
    Day,
    Date,
    DateAndHour,
    Empty
}

public enum IslandVisibility
{
    Smart,
    Automatic,
    AlwaysVisible
}

internal sealed record IslandPreferences
{
    static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Cortex", "preferences.json");
    static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public bool DockedAtBottom { get; init; }
    public IslandContent CompactContent { get; init; } = IslandContent.Hour;
    public IslandContent ExpandedContent { get; init; } = IslandContent.DateAndHour;
    public bool ShowMusicInCompactView { get; init; } = true;
    public bool ShowMusicInExpandedView { get; init; } = true;
    public bool ShowNotices { get; init; } = true;
    public IslandVisibility VisibilityMode { get; init; } = IslandVisibility.Smart;
    public bool ShowStatusLamp { get; init; } = true;

    internal static IslandPreferences Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var preferences = JsonSerializer.Deserialize<IslandPreferences>(File.ReadAllText(FilePath));
                if (preferences is not null)
                    return preferences with
                    {
                        CompactContent = Enum.IsDefined(preferences.CompactContent) ? preferences.CompactContent : IslandContent.Hour,
                        ExpandedContent = Enum.IsDefined(preferences.ExpandedContent) ? preferences.ExpandedContent : IslandContent.DateAndHour,
                        VisibilityMode = Enum.IsDefined(preferences.VisibilityMode) ? preferences.VisibilityMode : IslandVisibility.Smart
                    };
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            Trace.TraceWarning("Cortex: no se pudieron leer las preferencias. {0}", error.Message);
        }
        return new IslandPreferences();
    }

    internal void Save()
    {
        var directory = Path.GetDirectoryName(FilePath)!;
        var temporary = Path.Combine(directory, $"preferences-{Guid.NewGuid():N}.tmp");
        try
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(temporary, JsonSerializer.Serialize(this, JsonOptions));
            File.Move(temporary, FilePath, overwrite: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Trace.TraceWarning("Cortex: no se pudieron guardar las preferencias. {0}", error.Message);
            try { File.Delete(temporary); }
            catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException)
            {
                Trace.TraceWarning("Cortex: no se pudo retirar el archivo temporal. {0}", cleanup.Message);
            }
        }
    }
}
