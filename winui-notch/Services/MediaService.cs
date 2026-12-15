using Windows.Media.Control;
using Windows.Storage.Streams;

namespace DynamicNotch.Services;

public sealed class MediaInfo
{
    public string Title { get; set; } = "";
    public string Artist { get; set; } = "";
    public string Album { get; set; } = "";
    public string AppId { get; set; } = "";
    public string AppLabel { get; set; } = "Media";
    public bool IsPlaying { get; set; }
    public TimeSpan Position { get; set; }
    public TimeSpan Duration { get; set; }
    public byte[]? ThumbnailBytes { get; set; }

    public bool IsActive => !string.IsNullOrWhiteSpace(Title) || !string.IsNullOrWhiteSpace(Artist);

    public double Progress01 =>
        Duration.TotalMilliseconds <= 0
            ? 0
            : Math.Clamp(Position.TotalMilliseconds / Duration.TotalMilliseconds, 0, 1);
}

public enum MediaCommand
{
    PlayPause,
    Next,
    Previous
}

public sealed class MediaService : IDisposable
{
    private readonly object _gate = new();
    private MediaInfo _snapshot = new();
    private GlobalSystemMediaTransportControlsSessionManager? _manager;
    private GlobalSystemMediaTransportControlsSession? _session;
    private CancellationTokenSource? _cts;
    private Task? _loop;
    private MediaCommand? _pending;

    public event Action? Changed;

    public MediaInfo Snapshot
    {
        get { lock (_gate) return Clone(_snapshot); }
    }

    public async Task StartAsync()
    {
        _manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
        _manager.CurrentSessionChanged += (_, _) => _ = BindSessionAsync();
        await BindSessionAsync();

        _cts = new CancellationTokenSource();
        _loop = Task.Run(() => PollLoopAsync(_cts.Token));
    }

    public void Send(MediaCommand command)
    {
        lock (_gate) _pending = command;
    }

    public void Dispose()
    {
        _cts?.Cancel();
        try { _loop?.Wait(500); } catch { /* ignore */ }
        _cts?.Dispose();
        UnhookSession();
    }

    private async Task BindSessionAsync()
    {
        if (_manager is null) return;

        UnhookSession();
        _session = _manager.GetCurrentSession();
        if (_session is null)
        {
            Update(new MediaInfo());
            return;
        }

        _session.MediaPropertiesChanged += OnSessionChanged;
        _session.PlaybackInfoChanged += OnSessionChanged;
        _session.TimelinePropertiesChanged += OnSessionChanged;
        await RefreshAsync();
    }

    private void UnhookSession()
    {
        if (_session is null) return;
        try
        {
            _session.MediaPropertiesChanged -= OnSessionChanged;
            _session.PlaybackInfoChanged -= OnSessionChanged;
            _session.TimelinePropertiesChanged -= OnSessionChanged;
        }
        catch { /* session may already be gone */ }
        _session = null;
    }

    private void OnSessionChanged(GlobalSystemMediaTransportControlsSession sender, object args)
        => _ = RefreshAsync();

    private async Task PollLoopAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                await FlushCommandAsync();
                await RefreshAsync();
            }
            catch
            {
                // keep polling
            }

            // Slower when idle — big RAM/CPU win vs constant SMTC polling.
            var delayMs = 1200;
            lock (_gate)
            {
                if (_snapshot.IsPlaying) delayMs = 500;
                else if (_snapshot.IsActive) delayMs = 900;
            }
            try { await Task.Delay(delayMs, token); }
            catch (TaskCanceledException) { break; }
        }
    }

    private async Task FlushCommandAsync()
    {
        MediaCommand? cmd;
        lock (_gate)
        {
            cmd = _pending;
            _pending = null;
        }

        if (cmd is null || _session is null) return;

        switch (cmd)
        {
            case MediaCommand.PlayPause:
                var status = _session.GetPlaybackInfo().PlaybackStatus;
                if (status == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)
                    await _session.TryPauseAsync();
                else
                    await _session.TryPlayAsync();
                break;
            case MediaCommand.Next:
                await _session.TrySkipNextAsync();
                break;
            case MediaCommand.Previous:
                await _session.TrySkipPreviousAsync();
                break;
        }
    }

    private async Task RefreshAsync()
    {
        if (_session is null)
        {
            Update(new MediaInfo());
            return;
        }

        try
        {
            var props = await _session.TryGetMediaPropertiesAsync();
            var playback = _session.GetPlaybackInfo();
            var timeline = _session.GetTimelineProperties();

            var title = props.Title ?? "";
            var artist = props.Artist ?? "";
            byte[]? thumb;
            lock (_gate)
            {
                // Reuse cached art when the track didn't change — avoids allocating big buffers every poll.
                if (_snapshot.Title == title && _snapshot.Artist == artist && _snapshot.ThumbnailBytes is not null)
                    thumb = _snapshot.ThumbnailBytes;
                else
                    thumb = null;
            }

            if (thumb is null && props.Thumbnail is not null)
            {
                try
                {
                    using var stream = await props.Thumbnail.OpenReadAsync();
                    // Cap thumbnail decode size to keep working set small.
                    var size = (uint)Math.Min(stream.Size, 256 * 1024);
                    if (size > 0)
                    {
                        var reader = new DataReader(stream.GetInputStreamAt(0));
                        await reader.LoadAsync(size);
                        thumb = new byte[size];
                        reader.ReadBytes(thumb);
                        reader.Dispose();
                    }
                }
                catch
                {
                    thumb = null;
                }
            }

            var info = new MediaInfo
            {
                Title = title,
                Artist = artist,
                Album = props.AlbumTitle ?? "",
                AppId = _session.SourceAppUserModelId ?? "",
                AppLabel = FormatAppLabel(_session.SourceAppUserModelId),
                IsPlaying = playback.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing,
                Position = timeline.Position,
                Duration = timeline.EndTime - timeline.StartTime,
                ThumbnailBytes = thumb
            };

            Update(info);
        }
        catch
        {
            // session may disconnect mid-refresh
        }
    }

    private void Update(MediaInfo next)
    {
        lock (_gate)
        {
            if (Same(_snapshot, next)) return;
            _snapshot = next;
        }
        Changed?.Invoke();
    }

    private static bool Same(MediaInfo a, MediaInfo b) =>
        a.Title == b.Title
        && a.Artist == b.Artist
        && a.Album == b.Album
        && a.AppId == b.AppId
        && a.IsPlaying == b.IsPlaying
        && Math.Abs((a.Position - b.Position).TotalSeconds) < 0.8
        && a.Duration == b.Duration
        && ReferenceEquals(a.ThumbnailBytes, b.ThumbnailBytes);

    private static MediaInfo Clone(MediaInfo src) => new()
    {
        Title = src.Title,
        Artist = src.Artist,
        Album = src.Album,
        AppId = src.AppId,
        AppLabel = src.AppLabel,
        IsPlaying = src.IsPlaying,
        Position = src.Position,
        Duration = src.Duration,
        ThumbnailBytes = src.ThumbnailBytes
    };

    private static string FormatAppLabel(string? appId)
    {
        if (string.IsNullOrWhiteSpace(appId)) return "Media";
        var tail = appId.Split(['\\', '/', '!'], StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? appId;
        var stem = tail.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? Path.GetFileNameWithoutExtension(tail)
            : tail.Split('_')[0];
        var low = stem.ToLowerInvariant();
        if (low.Contains("spotify")) return "Spotify";
        if (low.Contains("chrome")) return "Chrome";
        if (low.Contains("msedge") || low.Contains("edge")) return "Edge";
        if (low.Contains("firefox")) return "Firefox";
        if (low.Contains("vlc")) return "VLC";
        if (low.Contains("itunes") || low.Contains("applemusic")) return "Apple Music";
        if (low.Contains("discord")) return "Discord";
        if (low.Contains("youtube")) return "YouTube";
        return string.IsNullOrEmpty(stem) ? "Media" : char.ToUpper(stem[0]) + stem[1..];
    }
}
