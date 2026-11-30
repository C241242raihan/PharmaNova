using Microsoft.AspNetCore.Mvc;
using PharmaNova.Security;

namespace PharmaNova.Controllers
{
    public class SalesHistoryController : Controller
    {
        [HasPermission("SalesHistory", "View")]
        public IActionResult Index()
        {
            return View();
        }
    }
}