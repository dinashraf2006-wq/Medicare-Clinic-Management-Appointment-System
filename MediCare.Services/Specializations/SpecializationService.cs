using MediCare.Data.Entities;
using MediCare.Data.Repositories;

namespace MediCare.Services.Specializations
{
    public class SpecializationService : ISpecializationService
    {
        private readonly IUnitOfWork _unitOfWork;
        public SpecializationService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }
        public async Task<IReadOnlyList<SpecialtizationDto>> GetAllSpecializationsAsync(string? search = null)
        {
            var specializations = await _unitOfWork.Specialization.GetAllWithDoctorsAsync(search);
            return specializations.Where(s => s is not null).Select(MapToDto).ToList();
        }

        private static SpecialtizationDto MapToDto(Specialization s)
        {
                var slug = s.Name?.Trim().ToLowerInvariant();
                var imageUrl = string.IsNullOrWhiteSpace(slug)
                    ? null
                    : $"/images/specialties/{slug}.jpg";

                return new SpecialtizationDto
                {
                    Id = s.Id,
                    Name = s.Name,
                    Description = s.Description,
                    DoctorCount = s.Doctors?.Count ?? 0,
                    ImageUrl = imageUrl
                };
        }
    }

    public interface ISpecializationService
    {
        Task<IReadOnlyList<SpecialtizationDto>> GetAllSpecializationsAsync(string? search = null);
    }
}
