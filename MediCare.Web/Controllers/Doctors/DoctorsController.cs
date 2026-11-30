using MediCare.Services.Doctors;
using MediCare.Services.Specializations;
using MediCare.Web.Models.Doctors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MediCare.Web.Controllers.Doctors
{
    public class DoctorsController : Controller
    {
        private readonly IDoctorService _doctorService;
        private readonly ISpecializationService _specializationService;
        public DoctorsController(IDoctorService doctorService, ISpecializationService specializationService)
        {
            _doctorService = doctorService;
            _specializationService = specializationService;
        }


        [HttpGet]
        public async Task<IActionResult> Index(string? searchTerm, string? specialty, decimal? minFee, decimal? maxFee, string? city = null,string? sortBy = null, int pageNumber = 1)
        {
            const int pageSize = 5;

            var doctors = await _doctorService.SearchDoctorsAsync(searchTerm, specialty, minFee, maxFee, city);
            var cities = await _doctorService.GetAvailableCitiesAsync();
            var specializations = await _specializationService.GetAllSpecializationsAsync();

            var sortedDoctors = sortBy switch
            {
                "price_asc" => doctors.OrderBy(d => d.ConsultationFee),
                "price_desc" => doctors.OrderByDescending(d => d.ConsultationFee),
                "name_asc" => doctors.OrderBy(d => d.FullName),
                _ => doctors
            };

            var orderedList = sortedDoctors.ToList();
            var totalCount = orderedList.Count;
            var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);

            if (pageNumber < 1)
                pageNumber = 1;
            else if (totalPages > 0 && pageNumber > totalPages)
                pageNumber = totalPages;

            var pagedDoctors = orderedList
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var viewModel = new DoctorSearchViewModel
            {
                DoctorName = searchTerm,
                Specialty = specialty,
                City = city,
                MinFee = minFee,
                MaxFee = maxFee,
                SortBy = sortBy,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = totalCount,
                AvailableCities = cities.ToList(),
                Specialties = specializations
                        .OrderBy(s => s.Name)
                        .Select(s => new SelectListItem
                        {
                            Value = s.Name,
                            Text = s.Name
                        })
                        .ToList(),
                Doctors = pagedDoctors
            };

            return View(viewModel);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var doctor = await _doctorService.GetDoctorByIdAsync(id);
            if (doctor == null)
                return NotFound();

            return View(doctor);
        }
    }
}

