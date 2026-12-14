using System;
using System.Globalization;

namespace Cortex;

internal static class IslandClock
{
    static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es-ES");

    internal static (string Prefix, string Main) Format(DateTime now, IslandContent content)
    {
        return content switch
        {
            IslandContent.Day => ("", now.ToString("dddd", Spanish)),
            IslandContent.Date => ("", now.ToString("ddd d MMM", Spanish)),
            IslandContent.DateAndHour => (now.ToString("ddd d MMM", Spanish) + "   │   ", now.ToString("HH:mm", Spanish)),
            IslandContent.Empty => ("", ""),
            _ => ("", now.ToString("HH:mm", Spanish))
        };
    }
}
