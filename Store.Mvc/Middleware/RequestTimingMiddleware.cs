namespace Store.Mvc.Middleware;

/// <summary>
/// Проміжне ПЗ, що вимірює, скільки триває обробка кожного запиту, і записує це в журнал.
/// Стоїть першим у конвеєрі, тому бачить усі запити (сторінки, статичні файли, помилки) і остаточний код стану.
/// </summary>
public class RequestTimingMiddleware(RequestDelegate next, ILogger<RequestTimingMiddleware> logger, TimeProvider timeProvider)
{
    // Довші запити пишемо як Warning, щоб їх було легко знайти в журналі
    public static readonly TimeSpan SlowRequestThreshold = TimeSpan.FromMilliseconds(500);

    public async Task InvokeAsync(HttpContext context)
    {
        var start = timeProvider.GetTimestamp();

        // До цього рядка — дорога «туди» (запит), після нього — дорога «назад» (відповідь)
        await next(context);

        var elapsed = timeProvider.GetElapsedTime(start);
        var level = elapsed > SlowRequestThreshold ? LogLevel.Warning : LogLevel.Information;
        logger.Log(level, "{Method} {Path} responded {StatusCode} in {ElapsedMs:0} ms",
            context.Request.Method, context.Request.Path, context.Response.StatusCode, elapsed.TotalMilliseconds);
    }
}
