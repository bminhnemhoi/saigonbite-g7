namespace SaigonBite.Business.Common;

// Business times are Vietnam local time (UTC+7). Injected so tests can fix the time (e.g. 18:10 for rush hour).
public interface IClock
{
    DateTime UtcNow { get; }
    DateTime VietnamNow { get; }
}

public sealed class VietnamClock : IClock
{
    public static readonly TimeSpan Offset = TimeSpan.FromHours(7);
    public DateTime UtcNow => DateTime.UtcNow;
    public DateTime VietnamNow => DateTime.UtcNow + Offset;

    public static DateTime ToVietnam(DateTime utc) => utc + Offset;
    public static DateTime ToUtc(DateTime vietnamLocal) => vietnamLocal - Offset;
}

// Test hook for the end-to-end run: Vietnam time starts at a chosen moment (e.g. 15:00, outside rush hour)
// and then moves on with the real clock, so the worked examples always price the same way.
public sealed class ShiftedClock : IClock
{
    private readonly TimeSpan _shift;
    public ShiftedClock(DateTime startVietnamTime) => _shift = startVietnamTime - (DateTime.UtcNow + VietnamClock.Offset);
    public DateTime VietnamNow => DateTime.UtcNow + VietnamClock.Offset + _shift;
    public DateTime UtcNow => VietnamNow - VietnamClock.Offset;
}

public sealed class FixedClock : IClock
{
    public FixedClock(DateTime vietnamNow) => VietnamNow = vietnamNow;
    public DateTime VietnamNow { get; set; }
    public DateTime UtcNow => VietnamNow - VietnamClock.Offset;
}
