using MediCare.Data;
using MediCare.Data.Entities;
using MediCare.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Web.Controllers;

[Authorize]
public class PatientDashboardController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;

    public PatientDashboardController(
        ApplicationDbContext dbContext,
        UserManager<ApplicationUser> userManager)
    {
        _dbContext = dbContext;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var fullName = string.IsNullOrWhiteSpace(user.FullName)
            ? (user.UserName ?? "Patient")
            : user.FullName.Trim();

        var vm = new PatientDashboardViewModel
        {
            FirstName = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "Patient",
            FullName = fullName
        };

        var patientId = await _dbContext.Patients
            .AsNoTracking()
            .Where(p => p.UserId == user.Id)
            .Select(p => (int?)p.Id)
            .FirstOrDefaultAsync();

        if (patientId is null) return View(vm);

        var pid = patientId.Value;
        var now = DateTime.Now;

        // 1. Next upcoming appointment
        var next = await _dbContext.Appointments
            .AsNoTracking()
            .Where(a => a.PatientId == pid && a.AppointmentDate >= now && a.Status != AppointmentStatus.Cancelled)
            .OrderBy(a => a.AppointmentDate)
            .Select(a => new
            {
                a.AppointmentDate,
                Doctor = a.Doctor!.User!.FullName,
                Specialty = a.Doctor.Specialization!.Name
            })
            .FirstOrDefaultAsync();

        if (next is not null)
        {
            vm.UpcomingSummaryTitle = FormatShortUpcoming(next.AppointmentDate, now);
            vm.UpcomingSummarySubtitle = $"{next.Doctor ?? "Assigned Doctor"} · {next.Specialty ?? "General Care"}";
        }

        // 2. Past appointments (latest 6)
        vm.AppointmentHistory = await _dbContext.Appointments
            .AsNoTracking()
            .Where(a => a.PatientId == pid)
            .OrderByDescending(a => a.AppointmentDate)
            .Take(4)
            .Select(a => new AppointmentHistoryItemViewModel
            {
                AppointmentId = a.Id,
                Date = a.AppointmentDate,
                DoctorName = a.Doctor!.User!.FullName ?? "Doctor",
                SpecialtyName = a.Doctor.Specialization!.Name ?? "General",
                StatusText = a.Status == AppointmentStatus.Cancelled
            ? "Cancelled"
            : (a.AppointmentDate < now ? "Completed" : a.Status.ToString())
            })
            .ToListAsync();

        // 3. Prescriptions & medications (top 4 items)
        var prescriptions = await _dbContext.Prescriptions
            .AsNoTracking()
            .Where(p => p.PatientId == pid && p.Status != PrescriptionStatus.Draft)
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new
            {
                Items = p.Items.Select(i => new
                {
                    i.Id,
                    i.MedicationName,
                    i.Dose,
                    i.Timing,
                    i.Frequency
                }).ToList()
            })
            .ToListAsync();

        vm.ActivePrescriptionsCount = prescriptions.Count;
        vm.PrescriptionsSubtitle = prescriptions.Count > 0
            ? $"{prescriptions.Sum(p => p.Items.Count)} prescribed item(s)"
            : "No active prescriptions";

        vm.TodaysMedications = prescriptions
            .SelectMany(p => p.Items)
            .Take(4)
            .Select(i => new TodayMedicationItemViewModel
            {
                PrescriptionItemId = i.Id,
                MedicationName = i.MedicationName,
                Subtitle = string.IsNullOrWhiteSpace(i.Timing) ? i.Dose : $"{i.Dose} · {i.Timing}",
                TimeOrStatusLabel = i.Frequency.ToString()
            })
            .ToList();

        // 4. Lab reports & medical records summaries
        var labs = _dbContext.MedicalDocuments
            .AsNoTracking()
            .Where(d => d.PatientId == pid && d.DocumentType == DocumentType.Report);

        vm.LabResultsCount = await labs.CountAsync();
        var latestLab = await labs.OrderByDescending(d => d.UploadedAt).Select(d => (DateTime?)d.UploadedAt).FirstOrDefaultAsync();
        vm.LabResultsSubtitle = latestLab.HasValue ? $"Updated {latestLab.Value:MMM d, yyyy}" : "No lab reports uploaded";

        var latestRecord = await _dbContext.MedicalRecords
            .AsNoTracking()
            .Where(r => r.PatientId == pid)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => (DateTime?)r.CreatedAt)
            .FirstOrDefaultAsync();

        if (latestRecord.HasValue)
        {
            vm.MedicalRecordsStatus = "All up to date";
            vm.MedicalRecordsSubtitle = $"Last visit {latestRecord.Value:MMM d, yyyy}";
        }

        return View(vm);
    }

    private static string FormatShortUpcoming(DateTime target, DateTime now)
    {
        if (target.Date == now.Date) return $"Today, {target:h:mm tt}";
        if (target.Date == now.Date.AddDays(1)) return $"Tomorrow, {target:h:mm tt}";
        return target.ToString("MMM d, h:mm tt");
    }

}