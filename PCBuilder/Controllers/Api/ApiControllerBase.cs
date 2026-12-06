using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MySqlConnector;

namespace PCBuilder.Controllers.Api;

// Base class for the catalog and administration APIs: errors are returned as
// { "message": "..." } with a Lithuanian text the page can show as is.
[DatabaseErrorFilter]
public abstract class ApiControllerBase : ControllerBase, IActionFilter
{
    protected ObjectResult Error(int status, string message) =>
        StatusCode(status, new { message });

    [NonAction]
    public void OnActionExecuting(ActionExecutingContext context)
    {
        if (!context.ModelState.IsValid)
        {
            context.Result = Error(400, "Neteisingi užklausos duomenys");
        }
    }

    [NonAction]
    public void OnActionExecuted(ActionExecutedContext context)
    {
    }
}

public class DatabaseErrorFilterAttribute : ExceptionFilterAttribute
{
    public override void OnException(ExceptionContext context)
    {
        // EF wraps connection failures, so the MySQL error may be an inner exception.
        for (Exception? error = context.Exception; error != null; error = error.InnerException)
        {
            if (error is not MySqlException)
            {
                continue;
            }

            context.HttpContext.RequestServices
                .GetRequiredService<ILogger<DatabaseErrorFilterAttribute>>()
                .LogError(context.Exception, "Database error");

            context.Result = new ObjectResult(new { message = "Duomenų bazės klaida. Patikrinkite, ar duomenų bazė veikia." })
            {
                StatusCode = 503
            };
            context.ExceptionHandled = true;
            return;
        }
    }
}
