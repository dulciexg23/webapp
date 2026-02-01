using Android.App;
using Android.Content;
using Android.OS;

namespace AudioTourApp.Platforms.Android;

[Activity(Label = "Quét QR", Theme = "@style/Maui.SplashTheme")]
public class QrScannerActivity : Activity
{
    public const string ResultKey = "QR_CODE";

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        var result = new Intent();
        result.PutExtra(ResultKey, string.Empty);
        SetResult(Result.Canceled, result);
        Finish();
    }
}
