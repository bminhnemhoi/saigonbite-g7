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

    // Shows the rule that rejected the request, e.g. "BR8 · This kitchen is full right now."
    protected void Fail(BusinessRuleException ex) => TempData["err"] = $"{ex.RuleId} · {ex.For(L.Code)}";

    protected IActionResult BackOr(string fallback)
    {
        var referer = Request.Headers.Referer.ToString();
        return Redirect(!string.IsNullOrEmpty(referer) && Url.IsLocalUrl(new Uri(referer).PathAndQuery) ? new Uri(referer).PathAndQuery : fallback);
    }
}
