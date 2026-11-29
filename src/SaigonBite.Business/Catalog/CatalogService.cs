using Microsoft.EntityFrameworkCore;
using SaigonBite.Business.Common;
using SaigonBite.Data;
using SaigonBite.Data.Entities;

namespace SaigonBite.Business.Catalog;

public sealed record HubMenu(Hub Hub, IReadOnlyList<Brand> Brands);

public sealed class VoucherInput
{
    public int? Id { get; set; }
    public string Code { get; set; } = "";
    public VoucherType Type { get; set; } = VoucherType.Percent;
    public decimal Value { get; set; }
    public decimal? MaxDiscount { get; set; }
    public decimal MinSubtotal { get; set; }
    public DateOnly ValidFrom { get; set; }
    public DateOnly ValidTo { get; set; }
    public bool IsActive { get; set; } = true;
}

public interface ICatalogService
{
    Task<IReadOnlyList<DeliveryArea>> AreasAsync(CancellationToken ct = default);
    Task<HubMenu> MenuForHubAsync(int hubId, CancellationToken ct = default);
    Task<IReadOnlyList<Brand>> BrandsWithItemsAsync(CancellationToken ct = default);
    Task UpdateMenuItemAsync(int itemId, decimal price, bool available, CancellationToken ct = default);
    Task SetBrandActiveAsync(int brandId, bool active, CancellationToken ct = default);
    Task<IReadOnlyList<Voucher>> VouchersAsync(CancellationToken ct = default);
    Task<Voucher?> FindVoucherAsync(string code, CancellationToken ct = default);
    Task SaveVoucherAsync(VoucherInput input, CancellationToken ct = default);
    Task SetVoucherActiveAsync(int id, bool active, CancellationToken ct = default);
}

// Menu & brands (A), vouchers (C) and delivery areas. Items and vouchers are deactivated, never deleted (FR24).
public sealed class CatalogService : ICatalogService
{
    private readonly SaigonBiteDbContext _db;
    public CatalogService(SaigonBiteDbContext db) => _db = db;

    public async Task<IReadOnlyList<DeliveryArea>> AreasAsync(CancellationToken ct = default) =>
        await _db.DeliveryAreas.Where(a => a.IsActive).OrderBy(a => a.Id).ToListAsync(ct);

    public async Task<HubMenu> MenuForHubAsync(int hubId, CancellationToken ct = default)
    {
        var hub = await _db.Hubs.SingleOrDefaultAsync(h => h.Id == hubId && h.IsActive, ct)
            ?? throw new NotFoundException("This hub is not available.");
        var brands = await _db.Brands.Where(b => b.IsActive && b.HubBrands.Any(hb => hb.HubId == hubId))
            .Include(b => b.Items.Where(i => i.IsActive).OrderBy(i => i.Price))
            .OrderBy(b => b.Name).ToListAsync(ct);
        return new HubMenu(hub, brands);
    }

    public async Task<IReadOnlyList<Brand>> BrandsWithItemsAsync(CancellationToken ct = default) =>
        await _db.Brands.Include(b => b.Items.OrderBy(i => i.Name)).Include(b => b.HubBrands).ThenInclude(hb => hb.Hub)
            .OrderBy(b => b.Name).ToListAsync(ct);

    public async Task UpdateMenuItemAsync(int itemId, decimal price, bool available, CancellationToken ct = default)
    {
        if (price <= 0 || price % 1000 != 0)
            throw new BusinessRuleException("FR29", "Price must be a positive amount in whole thousands of VND.", "Giá phải là số dương, chẵn nghìn đồng.");
        var item = await _db.MenuItems.SingleOrDefaultAsync(i => i.Id == itemId, ct) ?? throw new NotFoundException("Item not found.");
        item.Price = price;
        item.IsAvailable = available;
        await _db.SaveChangesAsync(ct);
    }

    public async Task SetBrandActiveAsync(int brandId, bool active, CancellationToken ct = default)
    {
        var brand = await _db.Brands.SingleOrDefaultAsync(b => b.Id == brandId, ct) ?? throw new NotFoundException("Brand not found.");
        brand.IsActive = active;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<Voucher>> VouchersAsync(CancellationToken ct = default) =>
        await _db.Vouchers.OrderByDescending(v => v.IsActive).ThenBy(v => v.Code).ToListAsync(ct);

    public Task<Voucher?> FindVoucherAsync(string code, CancellationToken ct = default)
    {
        var c = (code ?? "").Trim().ToUpperInvariant();
        return _db.Vouchers.SingleOrDefaultAsync(v => v.Code == c, ct);
    }

    public async Task SaveVoucherAsync(VoucherInput input, CancellationToken ct = default)
    {
        var code = (input.Code ?? "").Trim().ToUpperInvariant();
        if (code.Length < 3) throw new BusinessRuleException("BR9", "Voucher code must have at least 3 characters.", "Mã giảm giá có ít nhất 3 ký tự.");
        if (input.Value <= 0) throw new BusinessRuleException("BR9", "Voucher value must be positive.", "Giá trị giảm phải lớn hơn 0.");
        if (input.Type == VoucherType.Percent && input.Value > 100) throw new BusinessRuleException("BR9", "A percentage voucher cannot exceed 100%.", "Giảm theo % không vượt quá 100%.");
        if (input.ValidTo < input.ValidFrom) throw new BusinessRuleException("BR9", "The end date must be on or after the start date.", "Ngày kết thúc phải từ ngày bắt đầu trở đi.");
        if (await _db.Vouchers.AnyAsync(v => v.Code == code && v.Id != input.Id, ct))
            throw new BusinessRuleException("BR9", $"Voucher {code} already exists.", $"Mã {code} đã tồn tại.");

        var voucher = input.Id is { } id
            ? await _db.Vouchers.SingleOrDefaultAsync(v => v.Id == id, ct) ?? throw new NotFoundException("Voucher not found.")
            : _db.Vouchers.Add(new Voucher()).Entity;
        voucher.Code = code;
        voucher.Type = input.Type;
        voucher.Value = input.Value;
        voucher.MaxDiscount = input.Type == VoucherType.Percent ? input.MaxDiscount : null;
        voucher.MinSubtotal = input.MinSubtotal;
        voucher.ValidFrom = input.ValidFrom;
        voucher.ValidTo = input.ValidTo;
        voucher.IsActive = input.IsActive;
        await _db.SaveChangesAsync(ct);
    }

    public async Task SetVoucherActiveAsync(int id, bool active, CancellationToken ct = default)
    {
        var voucher = await _db.Vouchers.SingleOrDefaultAsync(v => v.Id == id, ct) ?? throw new NotFoundException("Voucher not found.");
        voucher.IsActive = active;
        await _db.SaveChangesAsync(ct);
    }
}
