using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using TableReserve.Core.Exceptions;

namespace TableReserve.Web.Filters;

/// <summary>
/// Exception-handling filter: business-rule failures become a friendly error page and
/// authorisation failures from the service layer become a 403, instead of a 500.
/// </summary>
public class BookingExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        switch (context.Exception)
        {
            case BookingException ex:
                context.Result = new ViewResult
                {
                    ViewName = "BookingError",
                    StatusCode = StatusCodes.Status409Conflict,
                    ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), context.ModelState)
                    {
                        Model = ex.Message
                    }
                };
                context.ExceptionHandled = true;
                break;

            case UnauthorizedAccessException:
                context.Result = new ForbidResult();
                context.ExceptionHandled = true;
                break;
        }
    }
}
