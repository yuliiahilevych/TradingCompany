using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;
using NUnit.Framework;
using Store.Mvc.Middleware;

namespace Store.Mvc.Tests;

[TestFixture]
public class RequestTimingMiddlewareTests
{
    private FakeTimeProvider _timeProvider = null!;
    private FakeLogger<RequestTimingMiddleware> _logger = null!;
    private DefaultHttpContext _context = null!;

    [SetUp]
    public void SetUp()
    {
        _timeProvider = new FakeTimeProvider();
        _logger = new FakeLogger<RequestTimingMiddleware>();
        _context = new DefaultHttpContext();
        _context.Request.Method = "GET";
        _context.Request.Path = "/Products";
    }

    // «Наступне» проміжне ПЗ для тесту: просуває годинник і задає код стану
    private RequestDelegate Next(TimeSpan duration, int statusCode)
    {
        return context =>
        {
            _timeProvider.Advance(duration);
            context.Response.StatusCode = statusCode;
            return Task.CompletedTask;
        };
    }

    [Test]
    public async Task InvokeAsync_FastRequest_CallsNextAndLogsInformation()
    {
        //Arrange
        var middleware = new RequestTimingMiddleware(Next(TimeSpan.FromMilliseconds(120), 200), _logger, _timeProvider);

        //Act
        await middleware.InvokeAsync(_context);

        //Assert
        var record = _logger.LatestRecord;
        Assert.That(record.Level, Is.EqualTo(LogLevel.Information));
        Assert.That(record.Message, Is.EqualTo("GET /Products responded 200 in 120 ms"));
    }

    [Test]
    public async Task InvokeAsync_SlowRequest_LogsWarning()
    {
        var middleware = new RequestTimingMiddleware(Next(TimeSpan.FromSeconds(2), 200), _logger, _timeProvider);

        await middleware.InvokeAsync(_context);

        Assert.That(_logger.LatestRecord.Level, Is.EqualTo(LogLevel.Warning));
    }

    [Test]
    public void InvokeAsync_NextThrows_ExceptionPassesThroughWithoutLog()
    {
        var middleware = new RequestTimingMiddleware(_ => throw new InvalidOperationException(), _logger, _timeProvider);

        Assert.ThrowsAsync<InvalidOperationException>(() => middleware.InvokeAsync(_context));
        Assert.That(_logger.Collector.Count, Is.Zero);
    }
}
