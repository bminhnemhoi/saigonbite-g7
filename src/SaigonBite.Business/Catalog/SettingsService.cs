using Microsoft.EntityFrameworkCore;
using SaigonBite.Business.Common;
using SaigonBite.Data;
using SaigonBite.Data.Entities;

namespace SaigonBite.Business.Catalog;

public interface ISettingsService
{
    Task<bool> IsHeavyRainAsync(CancellationToken ct = default);
    Task SetHeavyRainAsync(bool on, Actor admin, CancellationToken ct = default);
}

// Heavy-rain flag (BR5). Turning it on or off affects new orders only; placed orders keep their snapshot (BR17).
public sealed class SettingsService : ISettingsService
{
    private readonly SaigonBiteDbContext _db;
    private readonly IClock _clock;

    public SettingsService(SaigonBiteDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<bool> IsHeavyRainAsync(CancellationToken ct = default)
    {
        var s = await _db.SystemSettings.AsNoTracking().SingleOrDefaultAsync(x => x.Key == SystemSetting.HeavyRain, ct);
        return s?.Value == "on";
    }

    public async Task SetHeavyRainAsync(bool on, Actor admin, CancellationToken ct = default)
    {
        var s = await _db.SystemSettings.SingleOrDefaultAsync(x => x.Key == SystemSetting.HeavyRain, ct);
        if (s is null)
        {
            s = new SystemSetting { Key = SystemSetting.HeavyRain };
            _db.SystemSettings.Add(s);
        }
        s.Value = on ? "on" : "off";
        s.UpdatedAtUtc = _clock.UtcNow;
        s.UpdatedByUserId = admin.IsSystem ? null : admin.UserId;
        await _db.SaveChangesAsync(ct);
    }
}
