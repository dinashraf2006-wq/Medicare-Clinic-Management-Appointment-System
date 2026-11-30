using MediCare.Services.Specializations;

namespace MediCare.Web.Models.Specialties
{
    public class SpecialtiesViewModel
    {
        public string? SearchQuery { get; set; }
        public List<SpecialtizationDto> Specialties { get; set; } = new();
    }
}
