using Microsoft.AspNetCore.Mvc;
using PharmaNova.Security;

namespace PharmaNova.Controllers
{
    public class StockHistoryController : Controller
    {
        [HasPermission("StockHistory", "View")]
        public IActionResult Index()
        {
            return View();
        }
    }
}