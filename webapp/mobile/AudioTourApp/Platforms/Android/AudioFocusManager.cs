using Android.Content;

namespace AudioTourApp.Platforms.Android;

public sealed class AudioFocusManager : IDisposable
{
    public AudioFocusManager(Context context)
    {
    }

    public bool RequestFocus() => true;

    public void AbandonFocus()
    {
    }

    public void Dispose()
    {
        AbandonFocus();
    }
}
