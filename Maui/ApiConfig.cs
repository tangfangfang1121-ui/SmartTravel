namespace SmartTravel.Maui;

public static class ApiConfig
{
    // Android emulator routes to host machine via 10.0.2.2 instead of localhost
    public static string BaseUrl => DeviceInfo.Platform == DevicePlatform.Android
        //? "http://10.0.2.2:5141"
        //: "http://localhost:5141";        
        ? "http://43.131.3.78:5000"
        : "http://43.131.3.78:5000";
}
