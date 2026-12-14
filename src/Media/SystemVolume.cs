using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Threading;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace Cortex.Media;

internal sealed record VolumeState(float Level, bool Muted)
{
    internal float AudibleLevel => Muted ? 0 : Level;
}

internal sealed class SystemVolume(Dispatcher dispatcher) : IMMNotificationClient, IDisposable
{
    MMDeviceEnumerator? enumerator;
    MMDevice? device;
    AudioEndpointVolume? endpoint;
    int pending;
    bool registered;
    bool disposed;

    internal VolumeState? State { get; private set; }
    internal event Action<VolumeState?>? Changed;

    internal void Start()
    {
        try
        {
            enumerator = new MMDeviceEnumerator();
            enumerator.RegisterEndpointNotificationCallback(this);
            registered = true;
            BindDefaultEndpoint();
        }
        catch (Exception error) when (IsAudioError(error))
        {
            Publish(null);
        }
    }

    internal void SetLevel(float level) => Change(output =>
    {
        output.MasterVolumeLevelScalar = Math.Clamp(level, 0, 1);
        if (level > 0 && output.Mute)
            output.Mute = false;
    });

    internal void ToggleMute() => Change(output => output.Mute = !output.Mute);

    void Change(Action<AudioEndpointVolume> apply)
    {
        if (endpoint is null)
            return;
        try { apply(endpoint); }
        catch (Exception error) when (IsAudioError(error)) { BindDefaultEndpoint(); }
    }

    void BindDefaultEndpoint()
    {
        if (disposed || enumerator is null)
            return;

        ReleaseEndpoint();
        try
        {
            device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            endpoint = device.AudioEndpointVolume;
            endpoint.OnVolumeNotification += OnVolumeNotification;
        }
        catch (Exception error) when (IsAudioError(error))
        {
            ReleaseEndpoint();
        }
        ReadEndpoint();
    }

    void OnVolumeNotification(AudioVolumeNotificationData data)
    {
        if (Interlocked.Exchange(ref pending, 1) == 0)
            dispatcher.InvokeAsync(() =>
            {
                Interlocked.Exchange(ref pending, 0);
                if (!disposed)
                    ReadEndpoint();
            });
    }

    void ReadEndpoint()
    {
        try { Publish(endpoint is null ? null : new VolumeState(endpoint.MasterVolumeLevelScalar, endpoint.Mute)); }
        catch (Exception error) when (IsAudioError(error)) { Publish(null); }
    }

    void Publish(VolumeState? current)
    {
        if (State == current)
            return;
        State = current;
        Changed?.Invoke(current);
    }

    void ReleaseEndpoint()
    {
        if (endpoint is not null)
            endpoint.OnVolumeNotification -= OnVolumeNotification;
        try { device?.Dispose(); }
        catch (Exception error) when (IsAudioError(error)) { }
        endpoint = null;
        device = null;
    }

    public void OnDefaultDeviceChanged(DataFlow flow, Role role, string id)
    {
        if (flow == DataFlow.Render && role == Role.Multimedia)
            dispatcher.InvokeAsync(BindDefaultEndpoint);
    }

    public void OnDeviceStateChanged(string id, DeviceState state) { }
    public void OnDeviceAdded(string id) { }
    public void OnDeviceRemoved(string id) { }
    public void OnPropertyValueChanged(string id, PropertyKey key) { }

    public void Dispose()
    {
        disposed = true;
        ReleaseEndpoint();
        try
        {
            if (registered)
                enumerator?.UnregisterEndpointNotificationCallback(this);
        }
        catch (Exception error) when (IsAudioError(error)) { }
        enumerator?.Dispose();
    }

    static bool IsAudioError(Exception error) =>
        error is COMException or InvalidOperationException or UnauthorizedAccessException;
}
