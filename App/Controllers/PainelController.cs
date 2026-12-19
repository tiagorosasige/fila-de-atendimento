using Microsoft.AspNetCore.Mvc;

namespace App.Controllers
{
    public class PainelController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
