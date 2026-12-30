using Android.App;
using Android.Content;
using Android.Content.PM;
using Avalonia.Android;

namespace Filee.Android;

[Activity(Label = "File Converter", Theme = "@style/MyTheme.NoActionBar", Icon = "@drawable/app_icon",
    MainLauncher = true, Exported = true, LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode | ConfigChanges.KeyboardHidden)]
[IntentFilter(new[] { Intent.ActionSend }, Categories = new[] { Intent.CategoryDefault }, DataMimeType = "*/*")]
[IntentFilter(new[] { Intent.ActionSendMultiple }, Categories = new[] { Intent.CategoryDefault }, DataMimeType = "*/*")]
public class MainActivity : AvaloniaMainActivity
{
    public static MainActivity? Current { get; private set; }

    protected override void OnCreate(global::Android.OS.Bundle? savedInstanceState)
    {
        Current = this;
        base.OnCreate(savedInstanceState);
        HandleShareIntent(Intent);
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        HandleShareIntent(intent);
    }

    protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        AndroidStorage.HandleActivityResult(requestCode, resultCode, data);
    }

    /// <summary>Dark or light status/navigation bar icons to match the theme (MD3 = light background).</summary>
    public static void ApplySystemBarIcons(bool lightBackground)
    {
        var activity = Current;
        if (activity?.Window is not { } window)
            return;
        activity.RunOnUiThread(() =>
        {
            try
            {
                var controller = AndroidX.Core.View.WindowCompat.GetInsetsController(window, window.DecorView);
                controller.AppearanceLightStatusBars = lightBackground;
                controller.AppearanceLightNavigationBars = lightBackground;
            }
            catch
            {
            }
        });
    }

    private static void HandleShareIntent(Intent? intent)
    {
        if (intent?.Action is not (Intent.ActionSend or Intent.ActionSendMultiple))
            return;
        var uris = AndroidStorage.CollectUris(intent);
        if (uris.Count == 0)
            return;
        intent.SetAction(null);
        Task.Run(() =>
        {
            var picked = AndroidStorage.CopyToInbox(uris);
            if (picked.Count > 0)
                AndroidStorage.RaisePicked(picked);
        });
    }
}
