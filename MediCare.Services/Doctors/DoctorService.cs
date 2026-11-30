using MediCare.Data.Entities;
using MediCare.Data.Repositories;
using System.Numerics;

namespace MediCare.Services.Doctors
{
    public interface IDoctorService
    {
        Task<IEnumerable<DoctorDto>> SearchDoctorsAsync(string? doctorName, string? specialty, decimal? minFee, decimal? maxFee, string? city = null);
        Task<IEnumerable<string>> GetAvailableCitiesAsync();
        Task<IEnumerable<DoctorDto>> GetTopDoctorsAsync(int count = 4);
        Task<DoctorDto?> GetDoctorByIdAsync(int id);
    }

    public class DoctorService : IDoctorService
    {
        private readonly IUnitOfWork _unitOfWork;

        public DoctorService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IEnumerable<DoctorDto>> SearchDoctorsAsync(string? doctorName, string? specialty, decimal? minFee, decimal? maxFee, string? city = null)
        {
            var doctors = await _unitOfWork.Doctors.SearchDoctorsAsync(doctorName, specialty, minFee, maxFee, city);

            return doctors.Select(MapToDto);
        }

        public async Task<IEnumerable<string>> GetAvailableCitiesAsync()
        {
            var doctors = await _unitOfWork.Doctors.GetAllWithDetailsAsync();
            return doctors
                .Select(d => d.City)
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(c => c)
                .ToList();
        }

        public async Task<IEnumerable<DoctorDto>> GetTopDoctorsAsync(int count = 4)
        {
            var topDoctors = await _unitOfWork.Doctors.GetAllWithDetailsAsync();
            return topDoctors
               .Take(count)
               .Select(MapToDto).ToList();
        }

        public async Task<DoctorDto?> GetDoctorByIdAsync(int id)
        {
            var doctor = await _unitOfWork.Doctors.GetByIdWithDetailsAsync(id);

            return doctor is null ? null : MapToDto(doctor);
        }

        private static DoctorDto MapToDto(Doctor d) => new()
        {
            Id = d.Id,
            FullName = (d.User.FullName.StartsWith("Dr. ") ? d.User?.FullName : "Dr. " + d.User?.FullName) ?? "Dr. Unknown",
            SpecializationName = d.Specialization?.Name ?? "General",
            City = string.IsNullOrWhiteSpace(d.City) ? "Cairo" : d.City,
            ConsultationFee = d.ConsultationFee,
            Bio = string.IsNullOrWhiteSpace(d.Bio)
                    ? $"{d.User?.FullName} is an experienced {d.Specialization?.Name} specialist dedicated to clear, patient-centered care and evidence-based treatment."
                    : d.Bio,
            ProfileImageUrl = string.IsNullOrWhiteSpace(d.ProfileImageUrl)
        ? "/images/default-doctor.png"
        : d.ProfileImageUrl
        };
    }
}