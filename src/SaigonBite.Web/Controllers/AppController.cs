using Microsoft.AspNetCore.Mvc;
using SaigonBite.Business.Common;
using SaigonBite.Web.Infrastructure;

namespace SaigonBite.Web.Controllers;

// Controllers only bind input, call one service and pick a view. Rules live in SaigonBite.Business.
public abstract class AppController : Controller
{
    protected Lang L => HttpContext.RequestServices.GetRequiredService<Lang>();
    protected Actor Me => User.ToActor();

    protected void Ok(string vi, string en) => TempData["ok"] = L[vi, en];

    // Shows the localized explanation for a rule that rejected the request.
    protected void Fail(BusinessRuleException ex) => TempData["err"] = L.DisplayName(ex.For(L.Code));

    protected IActionResult BackOr(string fallback)
    {
        var referer = Request.Headers.Referer.ToString();
        return Redirect(!string.IsNullOrEmpty(referer) && Url.IsLocalUrl(new Uri(referer).PathAndQuery) ? new Uri(referer).PathAndQuery : fallback);
    }
}
