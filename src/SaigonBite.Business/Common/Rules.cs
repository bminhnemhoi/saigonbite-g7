namespace SaigonBite.Business.Common;

// Thresholds shared by hub load (UC2) and pricing (UC1), written once.
public static class Rules
{
    public const decimal MaxDistanceKm = 8.0m;           // BR2
    public const decimal QuietKitchenThreshold = 0.30m;  // BR7: load below 30% gets the Quiet Kitchen discount
    public const decimal FullHubThreshold = 0.90m;       // BR8: load at or above 90% refuses new orders
}
