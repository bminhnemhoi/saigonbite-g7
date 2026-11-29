using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using SaigonBite.Business;

namespace SaigonBite.Web;

public sealed class OrderErrorFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        context.Result = context.Exception switch
        {
            UnauthorizedAccessException => new StatusCodeResult(403),
            KeyNotFoundException => new NotFoundResult(),
            OrderRuleException exception => new ViewResult
            {
                ViewName = "Error",
                StatusCode = 409,
                ViewData = new Microsoft.AspNetCore.Mvc.ViewFeatures.ViewDataDictionary<string>(
                    new Microsoft.AspNetCore.Mvc.ModelBinding.EmptyModelMetadataProvider(), context.ModelState)
                { Model = exception.Message }
            },
            DbUpdateConcurrencyException => new ConflictObjectResult("The order changed. Refresh and retry."),
            HttpRequestException => new StatusCodeResult(502),
            _ => null
        };
        context.ExceptionHandled = context.Result is not null;
    }
}
