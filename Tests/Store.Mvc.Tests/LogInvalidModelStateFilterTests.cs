using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging.Testing;
using NUnit.Framework;
using Store.Mvc.Filters;

namespace Store.Mvc.Tests;

[TestFixture]
public class LogInvalidModelStateFilterTests
{
    private FakeLogger<LogInvalidModelStateFilter> _logger = null!;
    private ActionExecutingContext _context = null!;

    [SetUp]
    public void SetUp()
    {
        _logger = new FakeLogger<LogInvalidModelStateFilter>();
        var actionContext = new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor { DisplayName = "Register" });
        _context = new ActionExecutingContext(actionContext, [], new Dictionary<string, object?>(), new object());
    }

    [Test]
    public void OnActionExecuting_InvalidModel_LogsFieldNamesWithoutValues()
    {
        _context.ModelState.SetModelValue("Password", "abc", "abc");
        _context.ModelState.AddModelError("Password", "Закороткий пароль.");
        _context.ModelState.AddModelError("Login", "Введіть логін.");

        new LogInvalidModelStateFilter(_logger).OnActionExecuting(_context);

        var message = _logger.LatestRecord.Message;
        Assert.That(message, Does.Contain("Password"));
        Assert.That(message, Does.Contain("Login"));
        Assert.That(message, Does.Not.Contain("abc"), "Значення полів не потрапляють у журнал");
    }

    [Test]
    public void OnActionExecuting_ValidModel_LogsNothing()
    {
        new LogInvalidModelStateFilter(_logger).OnActionExecuting(_context);

        Assert.That(_logger.Collector.Count, Is.Zero);
    }
}
