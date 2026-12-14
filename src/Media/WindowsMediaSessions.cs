using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Windows.ApplicationModel;
using Windows.Media;
using Windows.Media.Control;
using Windows.Storage.Streams;
using Manager = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;
using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using PlaybackStatus = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus;

namespace Cortex.Media;

internal sealed record MediaSessionState
{
    internal string Source { get; init; } = "";
    internal string AppName { get; init; } = "";
    internal string Title { get; init; } = "";
    internal string Artist { get; init; } = "";
    internal ImageSource? Cover { get; init; }
    internal bool Playing { get; init; }
    internal bool CanPlayPause { get; init; }
    internal bool CanPrevious { get; init; }
    internal bool CanNext { get; init; }
    internal bool CanRepeat { get; init; }
    internal bool Repeating { get; init; }
    internal bool CanSeek { get; init; }
    internal TimeSpan Position { get; init; }
    internal TimeSpan Duration { get; init; }
    internal DateTimeOffset UpdatedAt { get; init; }
    internal double Rate { get; init; } = 1;
}

internal sealed class WindowsMediaSessions(Dispatcher dispatcher) : IDisposable
{
    const ulong MaxCoverBytes = 8 * 1024 * 1024;
    Manager? manager;
    Session? session;
    long metadataRevision;
    bool disposed;
    bool metadataReady;

    internal MediaSessionState State { get; private set; } = new();
    internal event Action<MediaSessionState>? Changed;

    internal async Task StartAsync()
    {
        try
        {
            var result = await Manager.RequestAsync();
            if (disposed)
                return;
            manager = result;
            manager.CurrentSessionChanged += OnCurrentSessionChanged;
            manager.SessionsChanged += OnSessionsChanged;
            BindCurrentSession();
        }
        catch (Exception error) when (IsMediaError(error)) { }
    }

    void BindCurrentSession()
    {
        if (disposed || manager is null)
            return;
        Session? current;
        try { current = manager.GetCurrentSession(); }
        catch (Exception error) when (IsMediaError(error)) { current = null; }
        if (Equals(current, session))
            return;

        DetachSession();
        session = current;
        metadataReady = false;
        if (current is null)
        {
            Publish(new MediaSessionState());
            return;
        }
        current.MediaPropertiesChanged += OnMediaPropertiesChanged;
        current.PlaybackInfoChanged += OnPlaybackInfoChanged;
        current.TimelinePropertiesChanged += OnTimelinePropertiesChanged;
        _ = ReadMetadataAsync(current);
    }

    async Task ReadMetadataAsync(Session current)
    {
        var revision = ++metadataRevision;
        string source = "", title = "", artist = "";
        IRandomAccessStreamReference? thumbnail = null;
        try
        {
            source = current.SourceAppUserModelId;
            var properties = await current.TryGetMediaPropertiesAsync();
            title = properties.Title ?? "";
            artist = properties.Artist ?? "";
            thumbnail = properties.Thumbnail;
        }
        catch (Exception error) when (IsMediaError(error)) { }
        if (!IsCurrent(current, revision))
            return;

        metadataReady = true;
        var cover = State.Title == title && State.Artist == artist && State.Source == source
            ? State.Cover : null;
        ReadPlayback(current, new MediaSessionState
        {
            Source = source,
            AppName = State.Source == source ? State.AppName : FindAppName(source),
            Title = title,
            Artist = artist,
            Cover = cover
        });
        if (thumbnail is null)
            return;

        var image = await DecodeCoverAsync(thumbnail);
        if (image is not null && IsCurrent(current, revision))
            Publish(State with { Cover = image });
    }

    static string FindAppName(string source)
    {
        if (string.IsNullOrEmpty(source))
            return "";
        if (source.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            return Path.GetFileNameWithoutExtension(source);
        try
        {
            var name = AppInfo.GetFromAppUserModelId(source).DisplayInfo.DisplayName;
            if (!string.IsNullOrWhiteSpace(name))
                return name;
        }
        catch (Exception error) when (IsMediaError(error) || error is ArgumentException) { }
        if (source.Length == 16 && ulong.TryParse(source, System.Globalization.NumberStyles.HexNumber, null, out _))
            return "";
        return source.Split('!')[0].Split('_')[0];
    }

    static async Task<ImageSource?> DecodeCoverAsync(IRandomAccessStreamReference thumbnail)
    {
        try
        {
            using var input = await thumbnail.OpenReadAsync();
            if (input.Size == 0 || input.Size > MaxCoverBytes)
                return null;
            using var reader = new DataReader(input.GetInputStreamAt(0));
            var length = await reader.LoadAsync((uint)input.Size);
            var bytes = new byte[length];
            reader.ReadBytes(bytes);
            using var stream = new MemoryStream(bytes);
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.DecodePixelWidth = 240;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception error) when (IsMediaError(error) || error is IOException or NotSupportedException or FormatException or ArgumentException)
        {
            return null;
        }
    }

    void ReadPlayback(Session current, MediaSessionState metadata)
    {
        try
        {
            var info = current.GetPlaybackInfo();
            var controls = info.Controls;
            var time = current.GetTimelineProperties();
            var playing = info.PlaybackStatus == PlaybackStatus.Playing;
            Publish(metadata with
            {
                Playing = playing,
                CanPlayPause = controls.IsPlayPauseToggleEnabled || (playing ? controls.IsPauseEnabled : controls.IsPlayEnabled),
                CanPrevious = controls.IsPreviousEnabled,
                CanNext = controls.IsNextEnabled,
                CanRepeat = controls.IsRepeatEnabled,
                Repeating = info.AutoRepeatMode == MediaPlaybackAutoRepeatMode.Track,
                CanSeek = controls.IsPlaybackPositionEnabled && time.EndTime > time.StartTime,
                Position = time.Position - time.StartTime,
                Duration = time.EndTime - time.StartTime,
                UpdatedAt = time.LastUpdatedTime,
                Rate = info.PlaybackRate ?? 1
            });
        }
        catch (Exception error) when (IsMediaError(error))
        {
            Publish(metadata);
        }
    }

    internal async Task PlayPauseAsync()
    {
        if (!metadataReady || session is not { } current || !State.CanPlayPause)
            return;
        try
        {
            var controls = current.GetPlaybackInfo().Controls;
            if (controls.IsPlayPauseToggleEnabled)
                await current.TryTogglePlayPauseAsync();
            else if (State.Playing)
                await current.TryPauseAsync();
            else
                await current.TryPlayAsync();
        }
        catch (Exception error) when (IsMediaError(error)) { RefreshPlayback(current); }
    }

    internal async Task SkipAsync(bool next)
    {
        if (!metadataReady || session is not { } current || (next ? !State.CanNext : !State.CanPrevious))
            return;
        try
        {
            if (next)
                await current.TrySkipNextAsync();
            else
                await current.TrySkipPreviousAsync();
        }
        catch (Exception error) when (IsMediaError(error)) { RefreshPlayback(current); }
    }

    internal async Task RepeatAsync(bool repeat)
    {
        if (!metadataReady || session is not { } current || !State.CanRepeat)
            return;
        try
        {
            if (!await current.TryChangeAutoRepeatModeAsync(repeat ? MediaPlaybackAutoRepeatMode.Track : MediaPlaybackAutoRepeatMode.None))
                RefreshPlayback(current);
        }
        catch (Exception error) when (IsMediaError(error)) { RefreshPlayback(current); }
    }

    internal async Task SeekAsync(TimeSpan position)
    {
        if (!metadataReady || session is not { } current || !State.CanSeek)
            return;
        try
        {
            var absolute = current.GetTimelineProperties().StartTime + position;
            if (!await current.TryChangePlaybackPositionAsync(absolute.Ticks))
                RefreshPlayback(current);
        }
        catch (Exception error) when (IsMediaError(error)) { RefreshPlayback(current); }
    }

    void RefreshPlayback(Session current)
    {
        if (!disposed && metadataReady && Equals(session, current))
            ReadPlayback(current, State);
    }

    bool IsCurrent(Session current, long revision) =>
        !disposed && Equals(session, current) && revision == metadataRevision;

    void Publish(MediaSessionState current)
    {
        if (State == current)
            return;
        State = current;
        Changed?.Invoke(current);
    }

    void OnCurrentSessionChanged(Manager sender, CurrentSessionChangedEventArgs args) => dispatcher.InvokeAsync(BindCurrentSession);
    void OnSessionsChanged(Manager sender, SessionsChangedEventArgs args) => dispatcher.InvokeAsync(BindCurrentSession);
    void OnMediaPropertiesChanged(Session sender, MediaPropertiesChangedEventArgs args) =>
        dispatcher.InvokeAsync(() => { if (!disposed && Equals(session, sender)) _ = ReadMetadataAsync(sender); });
    void OnPlaybackInfoChanged(Session sender, PlaybackInfoChangedEventArgs args) =>
        dispatcher.InvokeAsync(() => RefreshPlayback(sender));
    void OnTimelinePropertiesChanged(Session sender, TimelinePropertiesChangedEventArgs args) =>
        dispatcher.InvokeAsync(() => RefreshPlayback(sender));

    void DetachSession()
    {
        ++metadataRevision;
        if (session is null)
            return;
        session.MediaPropertiesChanged -= OnMediaPropertiesChanged;
        session.PlaybackInfoChanged -= OnPlaybackInfoChanged;
        session.TimelinePropertiesChanged -= OnTimelinePropertiesChanged;
        session = null;
    }

    public void Dispose()
    {
        disposed = true;
        DetachSession();
        if (manager is null)
            return;
        manager.CurrentSessionChanged -= OnCurrentSessionChanged;
        manager.SessionsChanged -= OnSessionsChanged;
        manager = null;
    }

    static bool IsMediaError(Exception error) =>
        error is COMException or InvalidOperationException or UnauthorizedAccessException;
}
