namespace HabitManager.Maui.Services;

public static class ApiConfig
{
    // true = īsts telefons (izmanto datora IP), false = emulators/simulators
    private const bool UseRealPhone = false;
    private const string ComputerIp = "192.168.1.115";  

    public static string BaseUrl =>
        UseRealPhone ? $"http://{ComputerIp}:5080/"
        : DeviceInfo.Platform == DevicePlatform.Android ? "http://10.0.2.2:5080/"
        : "http://localhost:5080/";

    public const string UserId = "demo-user-1";
}
