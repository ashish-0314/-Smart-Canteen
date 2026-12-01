namespace SmartCanteen.API.Models;

public static class OrderTypes
{
    public const string Takeaway = "Takeaway";
    public const string PreOrder = "PreOrder";
    public const string DineIn = "DineIn";
}

public static class OrderStatuses
{
    public const string Pending = "Pending";
    public const string Accepted = "Accepted";
    public const string Preparing = "Preparing";
    public const string Ready = "Ready";
    public const string Served = "Served";
    public const string Collected = "Collected";
    public const string Cancelled = "Cancelled";
}

public static class PaymentStatuses
{
    public const string Pending = "Pending";
    public const string Paid = "Paid";
    public const string Failed = "Failed";
    public const string Refunded = "Refunded";
}

public static class PaymentMethods
{
    public const string PayAtCounter = "PayAtCounter";
    public const string MockOnline = "MockOnline";
}
