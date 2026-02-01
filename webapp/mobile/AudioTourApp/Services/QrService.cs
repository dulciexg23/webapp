namespace AudioTourApp.Services;

public class QrService
{
    private static readonly string[] QrPrefixes = ["QR-POI-", "POI-"];

    public event Action<string>? OnQrScanned;
    private readonly SemaphoreSlim _scanGate = new(1, 1);

    public async Task<string?> ScanAsync()
    {
        await _scanGate.WaitAsync();
        try
        {
            return await ScanWithZxingAsync();
        }
        finally
        {
            _scanGate.Release();
        }
    }

    private async Task<string?> ScanWithZxingAsync()
    {
        var tcs = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);

        try
        {
            var status = await Permissions.CheckStatusAsync<Permissions.Camera>();
            if (status != PermissionStatus.Granted)
                status = await Permissions.RequestAsync<Permissions.Camera>();

            if (status != PermissionStatus.Granted)
                return await FallbackInputAsync();

            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                var nav = Shell.Current?.Navigation;
                if (nav is null)
                {
                    tcs.TrySetResult(await FallbackInputAsync());
                    return;
                }

                var scanPage = new QrScanPage();
                scanPage.OnScanned += code =>
                {
                    var normalized = NormalizePayload(code);
                    OnQrScanned?.Invoke(normalized);
                    tcs.TrySetResult(normalized);
                };
                scanPage.OnCancelled += () => tcs.TrySetResult(null);

                await nav.PushModalAsync(scanPage);
            });
        }
        catch
        {
            return await FallbackInputAsync();
        }

        return await tcs.Task;
    }

    private async Task<string?> FallbackInputAsync()
    {
        async Task<string?> PromptAsync()
        {
            var shell = Shell.Current;
            if (shell is null)
                return null;

            return await shell.DisplayPromptAsync(
                "Quét QR",
                "Nhập mã QR của điểm tham quan:",
                "Xác nhận",
                "Hủy",
                placeholder: "VD: QR-POI-001",
                maxLength: 50);
        }

        var result = MainThread.IsMainThread
            ? await PromptAsync()
            : await MainThread.InvokeOnMainThreadAsync(PromptAsync);

        if (!string.IsNullOrWhiteSpace(result))
        {
            result = NormalizePayload(result);
            OnQrScanned?.Invoke(result);
        }

        return result;
    }

    private static string NormalizePayload(string raw)
    {
        var value = raw.Trim();
        if (string.IsNullOrWhiteSpace(value))
            return raw;

        if (TryNormalizeKnownCode(value, out var directCode))
            return directCode;

        if (Uri.TryCreate(value, UriKind.Absolute, out var uri))
        {
            var queryCode = GetCodeFromUri(uri);
            if (!string.IsNullOrWhiteSpace(queryCode) && TryNormalizeKnownCode(queryCode, out var uriCode))
                return uriCode;

            var lastSegment = uri.Segments.LastOrDefault()?.Trim('/');
            if (!string.IsNullOrWhiteSpace(lastSegment) && TryNormalizeKnownCode(lastSegment, out var segmentCode))
                return segmentCode;
        }

        if (value.StartsWith("{") && value.EndsWith("}"))
        {
            try
            {
                using var json = System.Text.Json.JsonDocument.Parse(value);
                foreach (var propertyName in new[] { "qrCode", "code", "poiCode", "poiQrCode" })
                {
                    if (!json.RootElement.TryGetProperty(propertyName, out var property))
                        continue;

                    var propertyValue = property.GetString();
                    if (!string.IsNullOrWhiteSpace(propertyValue) &&
                        TryNormalizeKnownCode(propertyValue, out var jsonCode))
                    {
                        return jsonCode;
                    }
                }
            }
            catch
            {
            }
        }

        return value.ToUpperInvariant();
    }

    private static bool TryNormalizeKnownCode(string value, out string normalized)
    {
        var cleaned = value.Trim().Trim('/').Replace(" ", string.Empty).ToUpperInvariant();

        foreach (var prefix in QrPrefixes)
        {
            if (cleaned.StartsWith(prefix, StringComparison.Ordinal))
            {
                normalized = cleaned.StartsWith("QR-POI-", StringComparison.Ordinal)
                    ? cleaned
                    : $"QR-{cleaned}";
                return true;
            }
        }

        if (int.TryParse(cleaned, out var poiId) && poiId > 0)
        {
            normalized = $"QR-POI-{poiId:000}";
            return true;
        }

        normalized = string.Empty;
        return false;
    }

    private static string? GetCodeFromUri(Uri uri)
    {
        var query = uri.Query.TrimStart('?');
        if (string.IsNullOrWhiteSpace(query))
            return null;

        foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            if (parts.Length != 2)
                continue;

            var key = Uri.UnescapeDataString(parts[0]);
            if (!key.Equals("qr", StringComparison.OrdinalIgnoreCase) &&
                !key.Equals("code", StringComparison.OrdinalIgnoreCase) &&
                !key.Equals("poi", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            return Uri.UnescapeDataString(parts[1]);
        }

        return null;
    }
}

public class QrScanPage : ContentPage
{
    private static readonly string[] SampleCodes = ["QR-POI-001", "QR-POI-002", "QR-POI-003", "QR-POI-004"];

    public event Action<string>? OnScanned;
    public event Action? OnCancelled;

    public QrScanPage()
    {
        Title = "Quét QR";
        BackgroundColor = Colors.Black;

        var barcodeView = new ZXing.Net.Maui.Controls.CameraBarcodeReaderView
        {
            Options = new ZXing.Net.Maui.BarcodeReaderOptions
            {
                Formats = ZXing.Net.Maui.BarcodeFormat.QrCode,
                AutoRotate = true,
                Multiple = false,
            },
        };

        barcodeView.BarcodesDetected += (s, e) =>
        {
            var code = e.Results?.FirstOrDefault()?.Value;
            if (!string.IsNullOrEmpty(code))
            {
                MainThread.BeginInvokeOnMainThread(async () =>
                {
                    await Shell.Current.Navigation.PopModalAsync();
                    OnScanned?.Invoke(code);
                });
            }
        };

        var titleLabel = new Label
        {
            Text = "Quet ma QR de nghe thuyet minh",
            TextColor = Colors.White,
            FontSize = 18,
            FontAttributes = FontAttributes.Bold,
            HorizontalTextAlignment = TextAlignment.Center,
        };

        var descriptionLabel = new Label
        {
            Text = "Neu dang test tren emulator, hay dung nut nhap ma hoac ma mau ben duoi.",
            TextColor = Color.FromArgb("#E5E7EB"),
            FontSize = 13,
            HorizontalTextAlignment = TextAlignment.Center,
        };

        var sampleRow = new HorizontalStackLayout
        {
            Spacing = 8,
            HorizontalOptions = LayoutOptions.Center,
            Margin = new Thickness(0, 10, 0, 0),
        };

        foreach (var sampleCode in SampleCodes)
        {
            var sampleButton = new Button
            {
                Text = sampleCode,
                FontSize = 11,
                BackgroundColor = Color.FromArgb("#1F2937"),
                TextColor = Colors.White,
                CornerRadius = 16,
                Padding = new Thickness(14, 8),
                Margin = new Thickness(4),
            };

            sampleButton.Clicked += async (_, _) =>
            {
                await Shell.Current.Navigation.PopModalAsync();
                OnScanned?.Invoke(sampleCode);
            };

            sampleRow.Children.Add(sampleButton);
        }

        var manualInputButton = new Button
        {
            Text = "Nhap ma QR",
            BackgroundColor = Color.FromArgb("#F97316"),
            TextColor = Colors.White,
            CornerRadius = 18,
            Padding = new Thickness(18, 10),
            FontAttributes = FontAttributes.Bold,
        };
        manualInputButton.Clicked += async (_, _) =>
        {
            var result = await Shell.Current.DisplayPromptAsync(
                "Nhap ma QR",
                "Thu nhap QR-POI-001 de test nhanh audio:",
                "Xac nhan",
                "Huy",
                placeholder: "QR-POI-001",
                maxLength: 50);

            if (string.IsNullOrWhiteSpace(result))
                return;

            await Shell.Current.Navigation.PopModalAsync();
            OnScanned?.Invoke(result.Trim());
        };

        var cancelBtn = new Button
        {
            Text = "Hủy",
            BackgroundColor = Color.FromArgb("#334155"),
            TextColor = Colors.White,
            Margin = new Thickness(0, 10, 0, 0),
        };
        cancelBtn.Clicked += async (s, e) =>
        {
            await Shell.Current.Navigation.PopModalAsync();
            OnCancelled?.Invoke();
        };

        Content = new Grid
        {
            Children =
            {
                barcodeView,
                new VerticalStackLayout
                {
                    VerticalOptions = LayoutOptions.Fill,
                    Padding = new Thickness(20, 40, 20, 24),
                    Spacing = 0,
                    Children =
                    {
                        titleLabel,
                        descriptionLabel,
                        new Grid { VerticalOptions = LayoutOptions.Fill },
                        manualInputButton,
                        new ScrollView
                        {
                            Orientation = ScrollOrientation.Horizontal,
                            Content = sampleRow,
                        },
                        cancelBtn,
                    },
                },
            },
        };
    }
}
