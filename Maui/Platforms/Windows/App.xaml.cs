using Microsoft.UI.Xaml;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace Maui.WinUI
{
    /// <summary>
    /// Provides application-specific behavior to supplement the default Application class.
    /// </summary>
    public partial class App : MauiWinUIApplication
    {
        /// <summary>
        /// Initializes the singleton application object.  This is the first line of authored code
        /// executed, and as such is the logical equivalent of main() or WinMain().
        /// </summary>
        public App()
        {
            this.InitializeComponent();

            // Important: When using Microsoft.Maui.Controls.Maps on Windows platform, it is recommended to set Bing Maps token
            // If the following code reports an error, it means the MAUI map package structure in the current environment is different, you can temporarily comment it out to pass compilation first
            // Microsoft.Maui.Controls.PlatformConfiguration.WindowsSpecific.Application.SetMapServiceToken(this, "YOUR_BING_MAPS_KEY_HERE");
        }

        protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
    }

}
