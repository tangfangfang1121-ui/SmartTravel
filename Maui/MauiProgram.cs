using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Threading.Tasks;

namespace Maui
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
#if !WINDOWS
                .UseMauiMaps() // Temporarily disable native map initialization on Windows to resolve startup crash issues
#endif
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

#if DEBUG
    		builder.Logging.AddDebug();
#endif

            var app = builder.Build();

            // Register global unhandled exceptions to log crash information to a temporary file, helping to troubleshoot issues during the startup phase
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                try
                {
                    var ex = e.ExceptionObject as Exception;
                    LogException(ex, "AppDomain.UnhandledException");
                }
                catch { }
            };

            TaskScheduler.UnobservedTaskException += (s, e) =>
            {
                try
                {
                    LogException(e.Exception, "TaskScheduler.UnobservedTaskException");
                }
                catch { }
            };

            return app;
        }

        static void LogException(Exception? ex, string source)
        {
            try
            {
                var file = Path.Combine(Path.GetTempPath(), "maui-unhandled-exceptions.log");
                File.AppendAllText(file, $"--- {DateTime.UtcNow:O} [{source}] ---\n");
                if (ex != null)
                {
                    File.AppendAllText(file, ex.ToString() + "\n\n");
                }
                else
                {
                    File.AppendAllText(file, "(no exception object)\n\n");
                }
            }
            catch { }
        }
    }
}
