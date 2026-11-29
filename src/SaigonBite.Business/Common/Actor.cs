using SaigonBite.Data.Entities;

namespace SaigonBite.Business.Common;

// Who is asking. Built by the web layer from the signed-in user's claims.
public sealed record Actor(int UserId, UserRole Role, string Name, int? HubId = null, CustomerType? CustomerType = null)
{
    public static Actor System { get; } = new(0, UserRole.Admin, "System");
    public bool IsSystem => UserId == 0;
}
