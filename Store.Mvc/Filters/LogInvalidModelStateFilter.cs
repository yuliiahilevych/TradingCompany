using Microsoft.AspNetCore.Mvc.Filters;

namespace Store.Mvc.Filters;

/// <summary>
/// Фільтр дій: записує в журнал, які поля форми не пройшли перевірку. Фільтр, а не проміжне ПЗ,
/// бо ModelState існує лише в MVC після прив'язки моделі; проміжне ПЗ про нього нічого не знає.
/// </summary>
public class LogInvalidModelStateFilter(ILogger<LogInvalidModelStateFilter> logger) : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
        if (context.ModelState.IsValid)
        {
            return;
        }

        var fields = context.ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .Select(entry => entry.Key)
            .ToList();
        logger.LogInformation("Invalid input for {Action}: {Fields}", context.ActionDescriptor.DisplayName, fields);
    }

    public void OnActionExecuted(ActionExecutedContext context)
    {
    }
}
