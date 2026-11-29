using SaigonBite.Data.Entities;

namespace SaigonBite.Web.Models;

// What the price partial needs: the stored or quoted breakdown plus the inputs that explain each line.
public sealed record BreakdownVm(
    PriceBreakdown Price,
    decimal DistanceKm,
    decimal HubLoad,
    bool HeavyRain,
    DateTime PricedAtLocal,
    string? VoucherCode,
    string? VoucherProblem = null,
    bool IsSnapshot = false);
