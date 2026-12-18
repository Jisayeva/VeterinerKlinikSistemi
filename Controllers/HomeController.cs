using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Models.ViewModels;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Controllers
{
    public class HomeController : Controller
    {
        private readonly ClinicQueryService _queryService;

        public HomeController(ClinicQueryService queryService)
        {
            _queryService = queryService;
        }

        public async Task<IActionResult> Index()
        {
            var model = new HomeDashboardViewModel
            {
                Services = await _queryService.GetActiveServicesAsync(),
                Veterinarians = await _queryService.GetActiveVeterinariansAsync()
            };

            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
