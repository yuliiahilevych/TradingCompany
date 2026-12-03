using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Store.Mvc.Security;

namespace Store.Mvc.Controllers;

[Authorize(Roles = AppRoles.ProductManager)]
public class ManagerController : Controller
{
    // GET /Manager
    public IActionResult Index()
    {
        return View();
    }
}
