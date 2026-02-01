using Android.Content;
using Android.Media;
using AudioTourApp.Models;
using AudioTourApp.Platforms.Android;
using System.Diagnostics;

namespace AudioTourApp.Services;

/// <summary>
/// Narration engine:
/// - Queue narration events
/// - Prefer prerecorded audio, fallback to TTS
/// - Respect audio focus and cancellation
/// </summary>
public class NarrationService
{
    private static readonly TimeSpan HistoryDedupWindow = TimeSpan.FromSeconds(90);

    private readonly DatabaseService _db;
    private readonly ApiService _api;
    private readonly AudioCacheService _audioCache;
    private readonly AudioFocusManager _audioFocus;

    private readonly Queue<NarrationEvent> _queue = new();
    private bool _isPlaying;
    private CancellationTokenSource? _cts;

    public event Action<NarrationEvent>? OnNarrationStarted;
    public event Action<NarrationEvent>? OnNarrationFinished;
    public event Action<string>? OnAudioError;

    public NarrationService(DatabaseService db, ApiService api, AudioCacheService audioCache)
    {
        _db = db;
        _api = api;
        _audioCache = audioCache;

        var ctx = global::Android.App.Application.Context;
        _audioFocus = new AudioFocusManager(ctx);
    }

    public async Task EnqueueAsync(NarrationEvent narrationEvent)
    {
        _queue.Enqueue(narrationEvent);
        if (!_isPlaying)
            await ProcessQueueAsync();
    }

    public void StopAll()
    {
        _cts?.Cancel();
        _queue.Clear();
        _isPlaying = false;
    }

    private async Task ProcessQueueAsync()
    {
        _isPlaying = true;

        while (_queue.TryDequeue(out var evt))
        {
            _cts = new CancellationTokenSource();
            OnNarrationStarted?.Invoke(evt);

            try
            {
                var listenDurationSeconds = await PlayNarrationAsync(evt, _cts.Token);
                await SaveHistoryAsync(evt, listenDurationSeconds);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                OnAudioError?.Invoke(ex.Message);
            }
            finally
            {
                OnNarrationFinished?.Invoke(evt);
            }
        }

        _isPlaying = false;
    }

    private async Task<int?> PlayNarrationAsync(NarrationEvent evt, CancellationToken ct)
    {
        _audioFocus.RequestFocus();
        var stopwatch = Stopwatch.StartNew();

        try
        {
            var audioFile = await _db.GetAudioFileAsync(evt.Poi.Id, evt.LanguageCode);
            if (audioFile != null && !string.IsNullOrWhiteSpace(audioFile.FileUrl))
            {
                try
                {
                    var resolvedPath = audioFile.FileUrl;
                    if (!Path.IsPathRooted(resolvedPath))
                    {
                        resolvedPath = await _audioCache.CacheAudioAsync(
                            evt.Poi.Id,
                            evt.LanguageCode,
                            resolvedPath,
                            ct);

                        if (resolvedPath != audioFile.FileUrl)
                        {
                            audioFile.FileUrl = resolvedPath;
                            await _db.SyncAudioFilesAsync([audioFile]);
                        }
                    }

                    await PlayAudioFileAsync(resolvedPath, ct);
                    return ToListenDurationSeconds(stopwatch);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    OnAudioError?.Invoke($"Audio stream failed, fallback to TTS: {ex.Message}");
                }
            }

            var translation = await _db.GetTranslationAsync(evt.Poi.Id, evt.LanguageCode);
            if (translation != null && !string.IsNullOrWhiteSpace(translation.NarrativeText))
            {
                await PlayTtsAsync(translation.NarrativeText, evt.LanguageCode, ct);
                return ToListenDurationSeconds(stopwatch);
            }

            await PlayTtsAsync($"Ban dang o gan {evt.Poi.Name}", evt.LanguageCode, ct);
            return ToListenDurationSeconds(stopwatch);
        }
        finally
        {
            _audioFocus.AbandonFocus();
        }
    }

    private static async Task PlayTtsAsync(string text, string languageCode, CancellationToken ct)
    {
        var locale = await GetLocaleAsync(languageCode);
        var settings = new SpeechOptions
        {
            Locale = locale,
            Volume = 1.0f,
            Pitch = 1.0f,
        };

        await TextToSpeech.Default.SpeakAsync(text, settings, ct);
    }

    private static async Task<Locale?> GetLocaleAsync(string code)
    {
        var locales = await TextToSpeech.Default.GetLocalesAsync();
        return locales.FirstOrDefault(l => l.Language.StartsWith(code, StringComparison.OrdinalIgnoreCase));
    }

    private static async Task PlayAudioFileAsync(string url, CancellationToken ct)
    {
        var context = global::Android.App.Application.Context;
        using var mediaPlayer = new MediaPlayer();
        var completionSource = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        mediaPlayer.Prepared += (_, _) =>
        {
            try
            {
                mediaPlayer.Start();
            }
            catch (Exception ex)
            {
                completionSource.TrySetException(ex);
            }
        };

        mediaPlayer.Completion += (_, _) => completionSource.TrySetResult();
        mediaPlayer.Error += (_, args) =>
        {
            completionSource.TrySetException(
                new InvalidOperationException($"Audio playback failed: what={args.What}, extra={args.Extra}"));
            args.Handled = true;
        };

        using var cancellationRegistration = ct.Register(() =>
        {
            try
            {
                if (mediaPlayer.IsPlaying)
                    mediaPlayer.Stop();
            }
            catch
            {
            }

            completionSource.TrySetCanceled(ct);
        });

        var audioAttributesBuilder = new AudioAttributes.Builder();
        if (audioAttributesBuilder == null)
            throw new InvalidOperationException("Could not create audio attributes builder.");

        audioAttributesBuilder.SetUsage(AudioUsageKind.Media);
        audioAttributesBuilder.SetContentType(AudioContentType.Music);

        var audioAttributes = audioAttributesBuilder.Build();
        if (audioAttributes == null)
            throw new InvalidOperationException("Could not create audio attributes.");

        mediaPlayer.SetAudioAttributes(audioAttributes);
        if (Path.IsPathRooted(url) && File.Exists(url))
        {
            mediaPlayer.SetDataSource(url);
        }
        else
        {
            var uri = global::Android.Net.Uri.Parse(url)
                ?? throw new InvalidOperationException("Audio URL is invalid.");

            mediaPlayer.SetDataSource(context, uri);
        }

        mediaPlayer.PrepareAsync();

        await completionSource.Task;
    }

    private async Task SaveHistoryAsync(NarrationEvent evt, int? listenDurationSeconds)
    {
        var sessionId = GetOrCreatePreference("session_id");
        var deviceId = GetOrCreatePreference("device_id");
        var triggerType = evt.TriggerType.ToString().ToLowerInvariant();

        var isDuplicate = await _db.HasRecentDuplicateHistoryAsync(
            evt.Poi.Id,
            evt.LanguageCode,
            triggerType,
            sessionId,
            deviceId,
            HistoryDedupWindow);

        if (isDuplicate)
            return;

        var history = new NarrationHistory
        {
            PoiId = evt.Poi.Id,
            LanguageCode = evt.LanguageCode,
            TriggerType = triggerType,
            ListenDurationSeconds = listenDurationSeconds,
            SessionId = sessionId,
            DeviceId = deviceId,
        };

        await _db.AddHistoryAsync(history);

        var synced = await _api.RecordHistoryAsync(history);
        if (!synced)
            return;

        history.IsSynced = true;
        await _db.UpdateHistoryAsync(history);
    }

    private static string GetOrCreatePreference(string key)
    {
        var value = Preferences.Get(key, string.Empty);
        if (!string.IsNullOrWhiteSpace(value))
            return value;

        value = Guid.NewGuid().ToString("N");
        Preferences.Set(key, value);
        return value;
    }

    private static int ToListenDurationSeconds(Stopwatch stopwatch)
        => Math.Max(1, (int)Math.Round(stopwatch.Elapsed.TotalSeconds));
}
