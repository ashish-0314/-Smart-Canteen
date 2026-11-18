namespace SmartCanteen.API.Security;

public static class AppRoles
{
    public const string Customer = "Customer";
    public const string Admin = "Admin";
    public const string KitchenStaff = "KitchenStaff";
    public const string CanteenStaff = "CanteenStaff";

    public const string Staff = Admin + "," + KitchenStaff + "," + CanteenStaff;
}
