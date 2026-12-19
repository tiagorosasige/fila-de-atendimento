using Microsoft.AspNetCore.Mvc;

namespace App.Controllers
{
    public class ResumoController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
