using Android.App;
using Android.Runtime;
using Avalonia;
using Avalonia.Android;

namespace Filee.Android;

[Application]
public class AndroidApp : AvaloniaAndroidApplication<App>
{
    protected AndroidApp(nint javaReference, JniHandleOwnership transfer) : base(javaReference, transfer) { }
}
