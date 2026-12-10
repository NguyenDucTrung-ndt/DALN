namespace TruckLink.Constants;

public static class AppRoles
{
    public const string Driver = "Driver";
    public const string Shipper = "Shipper";
    public const string Admin = "Admin";
    public const string Dispatcher = "Dispatcher";
    public const string AdminOrDispatcher = $"{Admin},{Dispatcher}";
}
