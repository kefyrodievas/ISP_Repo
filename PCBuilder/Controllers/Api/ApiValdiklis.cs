using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MySqlConnector;

namespace PCBuilder.Controllers.Api;

[DuomenuBazesKlaidos]
public abstract class ApiValdiklis : ControllerBase, IActionFilter
{
    protected ObjectResult Klaida(int status, string pranesimas) =>
        StatusCode(status, new { pranesimas });

    [NonAction]
    public void OnActionExecuting(ActionExecutingContext context)
    {
        if (!context.ModelState.IsValid)
        {
            context.Result = Klaida(400, "Neteisingi užklausos duomenys");
        }
    }

    [NonAction]
    public void OnActionExecuted(ActionExecutedContext context)
    {
    }
}

public class DuomenuBazesKlaidosAttribute : ExceptionFilterAttribute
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
                .GetRequiredService<ILogger<DuomenuBazesKlaidosAttribute>>()
                .LogError(context.Exception, "Duomenų bazės klaida");

            context.Result = new ObjectResult(new { pranesimas = "Duomenų bazės klaida. Patikrinkite, ar duomenų bazė veikia." })
            {
                StatusCode = 503
            };
            context.ExceptionHandled = true;
            return;
        }
    }
}
