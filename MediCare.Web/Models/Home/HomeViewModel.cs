using MediCare.Services.Doctors;
using MediCare.Services.Specializations;

namespace MediCare.Web.Models.Home
{
    public class HomeViewModel
    {
        public List<SpecialtizationDto> FeaturedSpecialties { get; set; } = new();
        public List<DoctorDto> TopDoctors { get; set; } = new();
        public List<string> AvailableCities { get; set; } = new();
    }
}
