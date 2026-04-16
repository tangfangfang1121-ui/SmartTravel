using Microsoft.Extensions.DependencyInjection;

namespace Maui
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            SmartTravel.Maui.AppState.Current.LoadFromPreferences(); 
            // We now drop them ALWAYS into AppShell (since we want them to search anyway)
            // But if they try to access Favorites/Plan, Shell Route Guard will kick them out to Login page
            return new Window(new AppShell());
        }
    }
}
