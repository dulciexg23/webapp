using System.Net.Http;
using System.Diagnostics;

namespace AudioTourApp.Services;

public class AudioCacheService
{
    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(15),
    };

    private readonly string _cacheDirectory;

    public AudioCacheService()
    {
        HttpClient.DefaultRequestHeaders.UserAgent.ParseAdd("AudioTourApp/1.0");

        _cacheDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "audio-cache");

        Directory.CreateDirectory(_cacheDirectory);
    }

    public async Task<string> CacheAudioAsync(int poiId, string languageCode, string sourceUrl, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sourceUrl))
            return sourceUrl;

        if (!Uri.TryCreate(sourceUrl, UriKind.Absolute, out var uri))
            return sourceUrl;

        if (uri.Scheme is not ("http" or "https"))
            return sourceUrl;

        var extension = Path.GetExtension(uri.AbsolutePath);
        if (string.IsNullOrWhiteSpace(extension))
            extension = ".mp3";

        var safeLanguage = string.Concat(languageCode.Where(ch => char.IsLetterOrDigit(ch) || ch is '-' or '_'));
        if (string.IsNullOrWhiteSpace(safeLanguage))
            safeLanguage = "vi";

        var destinationPath = Path.Combine(_cacheDirectory, $"poi-{poiId}-{safeLanguage}{extension}");
        if (File.Exists(destinationPath) && new FileInfo(destinationPath).Length > 0)
            return destinationPath;

        var tempPath = destinationPath + ".download";

        try
        {
            Debug.WriteLine($"[AudioCacheService] Downloading {uri}");
            using var response = await HttpClient.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var input = await response.Content.ReadAsStreamAsync(cancellationToken);
            await using var output = File.Create(tempPath);
            await input.CopyToAsync(output, cancellationToken);
            await output.FlushAsync(cancellationToken);

            if (File.Exists(destinationPath))
                File.Delete(destinationPath);

            File.Move(tempPath, destinationPath);
            Debug.WriteLine($"[AudioCacheService] Cached {destinationPath}");
            return destinationPath;
        }
        catch
        {
            if (File.Exists(tempPath))
                File.Delete(tempPath);

            Debug.WriteLine($"[AudioCacheService] Failed {uri}");
            return sourceUrl;
        }
    }
}
