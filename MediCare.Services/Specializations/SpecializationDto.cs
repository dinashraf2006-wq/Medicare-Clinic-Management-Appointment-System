using System;
using System.Collections.Generic;
using System.Text;

namespace MediCare.Services.Specializations
{
    public class SpecialtizationDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int DoctorCount { get; set; }
        public string? ImageUrl { get; set; }
    }
}
