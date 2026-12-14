using System;

namespace Cortex;

internal sealed record IslandNotice(string Title, string Message);

internal static class IslandDisplay
{
    internal static (string Prefix, string Main) Format(
        DateTime now, IslandPreferences preferences, bool expanded, string? track, IslandNotice? notice)
    {
        const string separator = "   │   ";
        if (preferences.ShowNotices && notice is not null)
            return (notice.Title + separator, notice.Message);

        var content = expanded ? preferences.ExpandedContent : preferences.CompactContent;
        if (!expanded && preferences.ShowMusicInCompactView && track is not null)
            return ("", $"♫ {track}");

        var clock = IslandClock.Format(now, content);
        if (!expanded || !preferences.ShowMusicInExpandedView || track is null)
            return clock;

        return clock.Main.Length == 0
            ? ("", $"♫ {track}")
            : (clock.Prefix, clock.Main + separator + track);
    }
}
