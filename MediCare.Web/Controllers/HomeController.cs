using MediCare.Web.Models;
using MediCare.Web.Models.Home;
using MediCare.Services.Doctors;
using MediCare.Services.Specializations;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace MediCare.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly IDoctorService _doctorService;
        private readonly ISpecializationService _specializationService;

        public HomeController(IDoctorService doctorService, ISpecializationService specializationService)
        {
            _doctorService = doctorService;
            _specializationService = specializationService;
        }

        // GET: /Home/Index
        public async Task<IActionResult> Index()
        {
            var cities = await _doctorService.GetAvailableCitiesAsync();
            var topDoctors = await _doctorService.GetTopDoctorsAsync(4);
            var specializations = await _specializationService.GetAllSpecializationsAsync();

            var viewModel = new HomeViewModel
            {
                AvailableCities = cities.ToList(),
                TopDoctors = topDoctors.ToList(),
                FeaturedSpecialties = specializations.Take(4).ToList()
            };

            return View(viewModel);
        }

        public IActionResult ForDoctors()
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
