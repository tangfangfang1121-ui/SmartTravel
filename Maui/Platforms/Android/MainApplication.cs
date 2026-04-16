using Android.App;
using Android.Runtime;

namespace Maui
{
    [Application(UsesCleartextTraffic = true)] // 添加这一行
    public class MainApplication : MauiApplication
    {
        public MainApplication(IntPtr handle, JniHandleOwnership ownership)
            : base(handle, ownership)
        {
        }

        protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
    }
}
