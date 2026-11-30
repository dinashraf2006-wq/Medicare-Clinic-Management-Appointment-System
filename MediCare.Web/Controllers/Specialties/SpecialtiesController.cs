using MediCare.Services.Specializations;
using MediCare.Web.Models.Specialties;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers.Specialties
{
    public class SpecialtiesController : Controller
    {
        private readonly ISpecializationService _specializationService;

        public SpecialtiesController(ISpecializationService specializationService)
        {
            _specializationService = specializationService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? search)
        {
            var specializations = await _specializationService.GetAllSpecializationsAsync(search);

            var model = new SpecialtiesViewModel
            {
                SearchQuery = search,
                Specialties = specializations.ToList()
            };

            return View(model);
        }
    }
}
