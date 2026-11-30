using MediCare.Data.Entities;
using MediCare.Data.Repositories;
using MediCare.Services.Booking;
using MediCare.Services.Doctors;
using MediCare.Services.MedicalRecords;
using MediCare.Web.Models;
using MediCare.Web.Models.DoctorDashboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;

namespace MediCare.Web.Controllers {

[Authorize(Roles = "Doctor")]
public class DoctorDashboardController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDoctorService _doctorService;
    private readonly IMedicalRecordService _medicalRecordService;
    private readonly IPrescriptionService _prescriptionService;
    private readonly IDoctorAvailabilityProvider _availabilityProvider;

    public DoctorDashboardController(
        UserManager<ApplicationUser> userManager,
        IUnitOfWork unitOfWork,
        IDoctorService doctorService,
        IMedicalRecordService medicalRecordService,
        IPrescriptionService prescriptionService,
        IDoctorAvailabilityProvider availabilityProvider)
    {
        _userManager = userManager;
        _unitOfWork = unitOfWork;
        _doctorService = doctorService;
        _medicalRecordService = medicalRecordService;
        _prescriptionService = prescriptionService;
        _availabilityProvider = availabilityProvider;
    }

    private async Task<(ApplicationUser? User, Doctor? Doctor, DoctorDto? Info)> GetCurrentDoctorContextAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return (null, null, null);

        var doctor = await _unitOfWork.Repository<Doctor>()
            .FirstOrDefaultAsync(d => d.UserId == user.Id);
        if (doctor == null)
            return (user, null, null);

        var info = await _doctorService.GetDoctorByIdAsync(doctor.Id);
        ViewBag.DoctorName = string.IsNullOrWhiteSpace(user.FullName) ? user.UserName : user.FullName;
        ViewBag.DoctorInfo = info;

        return (user, doctor, info);
    }

    public async Task<IActionResult> Index(int? patientId = null)
    {
        var (user, doctor, _) = await GetCurrentDoctorContextAsync();
        if (user == null) return Challenge();
        if (doctor == null) return NotFound("Doctor profile not found for this account.");

        var patients = await _medicalRecordService.GetDoctorPatientsAsync(doctor.Id);
        var feed = await _medicalRecordService.GetDoctorFeedAsync(doctor.Id, filter: null, search: null);
        var prescriptions = await _prescriptionService.GetDoctorPrescriptionsAsync(doctor.Id, search: null);
        var workingPeriods = await _availabilityProvider.GetWorkingPeriodsAsync(doctor.Id, DateOnly.FromDateTime(DateTime.Today));

        var selectedPatientId = patientId ?? patients.FirstOrDefault()?.Id;
        var selectedHistory = selectedPatientId.HasValue
            ? await _medicalRecordService.GetPatientHistoryForDoctorAsync(doctor.Id, selectedPatientId.Value)
            : null;

        ViewBag.PatientsCount = patients.Count;
        ViewBag.FeedCount = feed.Count;
        ViewBag.PrescriptionsCount = prescriptions.Count;
        ViewBag.WorkingPeriods = workingPeriods;

        return View((Patients: patients, Feed: feed, SelectedHistory: selectedHistory));
    }

    public async Task<IActionResult> Patients(string? search = null, string? status = null, int? selectedPatientId = null)
    {
        var (user, doctor, _) = await GetCurrentDoctorContextAsync();
        if (user == null) return Challenge();
        if (doctor == null) return NotFound("Doctor profile not found for this account.");

        var rows = await BuildPatientRowsAsync(doctor.Id);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            rows = rows.Where(r =>
                r.FullName.ToLowerInvariant().Contains(term) ||
                r.Condition.ToLowerInvariant().Contains(term) ||
                r.PatientCode.ToLowerInvariant().Contains(term) ||
                (r.Allergies != null && r.Allergies.ToLowerInvariant().Contains(term))).ToList();
        }

        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            rows = rows.Where(r => r.Status.Equals(status.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        }

        ViewBag.SearchTerm = search;
        ViewBag.StatusFilter = status ?? "All";
        ViewBag.SelectedPatientHistory = selectedPatientId.HasValue
            ? await _medicalRecordService.GetPatientHistoryForDoctorAsync(doctor.Id, selectedPatientId.Value)
            : null;

        return View(rows);
    }

    [HttpGet]
    public async Task<IActionResult> Appointments(string? tab = "Requests", string? search = null)
    {
        var (user, doctor, _) = await GetCurrentDoctorContextAsync();
        if (user == null) return Challenge();
        if (doctor == null) return NotFound("Doctor profile not found for this account.");

        var patients = await _medicalRecordService.GetDoctorPatientsAsync(doctor.Id);
        var allAppointments = (await _unitOfWork.Repository<Appointment>().FindAsync(a => a.DoctorId == doctor.Id)).ToList();
        var patientLookup = patients.ToDictionary(p => p.Id);
        var today = DateTime.Today;
        var monthStart = new DateTime(today.Year, today.Month, 1);

        var mapped = allAppointments
            .Select(a =>
            {
                patientLookup.TryGetValue(a.PatientId, out var p);
                return new DoctorAppointmentRowViewModel
                {
                    Id = a.Id,
                    PatientId = a.PatientId,
                    PatientName = p?.User?.FullName ?? $"Patient #{a.PatientId}",
                    PatientMeta = $"#PT-{a.PatientId:D5}",
                    AppointmentDate = a.AppointmentDate.Date,
                    StartTime = a.StartTime,
                    Reason = string.IsNullOrWhiteSpace(a.PatientNotes) ? "General consultation" : a.PatientNotes.Trim(),
                    Status = a.Status
                };
            })
            .OrderBy(a => a.AppointmentDate)
            .ThenBy(a => a.StartTime)
            .ToList();

        var activeTab = string.IsNullOrWhiteSpace(tab) ? "Requests" : tab;
        var filtered = mapped.Where(a => activeTab switch
        {
            "Upcoming" => a.Status.Equals("Confirmed", StringComparison.OrdinalIgnoreCase) && a.AppointmentDate >= today,
            "Completed" => a.Status.Equals("Completed", StringComparison.OrdinalIgnoreCase),
            "Cancelled" => a.Status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase) || a.Status.Equals("Declined", StringComparison.OrdinalIgnoreCase),
            _ => a.Status.Equals("Pending", StringComparison.OrdinalIgnoreCase)
        });

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            filtered = filtered.Where(a =>
                a.PatientName.ToLowerInvariant().Contains(term) ||
                a.Reason.ToLowerInvariant().Contains(term) ||
                a.PatientMeta.ToLowerInvariant().Contains(term));
        }

        var vm = new DoctorAppointmentsViewModel
        {
            TodayCount = mapped.Count(a => a.AppointmentDate == today && !a.Status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase)),
            TodayCompletedCount = mapped.Count(a => a.AppointmentDate == today && a.Status.Equals("Completed", StringComparison.OrdinalIgnoreCase)),
            PendingCount = mapped.Count(a => a.Status.Equals("Pending", StringComparison.OrdinalIgnoreCase)),
            NoShowsMonthCount = mapped.Count(a =>
                a.AppointmentDate >= monthStart &&
                a.AppointmentDate < today &&
                (a.Status.Equals("Pending", StringComparison.OrdinalIgnoreCase) || a.Status.Equals("Confirmed", StringComparison.OrdinalIgnoreCase))),
            ActiveTab = activeTab,
            Search = search,
            Appointments = filtered.ToList(),
            DoctorPatients = patients.Select(p => (p.Id, p.User?.FullName ?? $"Patient #{p.Id}")).ToList()
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateAppointmentStatus(int id, string status, string? tab = "Requests", string? search = null)
    {
        var (user, doctor, _) = await GetCurrentDoctorContextAsync();
        if (user == null) return Challenge();
        if (doctor == null) return NotFound();

        var appointment = await _unitOfWork.Appointments.GetByIdAsync(id);
        if (appointment == null || appointment.DoctorId != doctor.Id)
            return NotFound();

        if (status is "Confirmed" or "Cancelled" or "Completed")
        {
            appointment.Status = status;
            await _unitOfWork.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Appointments), new { tab, search });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateAppointment(int patientId, DateTime appointmentDate, TimeSpan startTime, string visitType = "In-clinic", string? patientNotes = null)
    {
        var (user, doctor, _) = await GetCurrentDoctorContextAsync();
        if (user == null) return Challenge();
        if (doctor == null) return NotFound();

        await _unitOfWork.Appointments.AddAsync(new Appointment
        {
            DoctorId = doctor.Id,
            PatientId = patientId,
            AppointmentDate = appointmentDate.Date,
            StartTime = startTime,
            Status = "Confirmed",
            PatientNotes = string.IsNullOrWhiteSpace(patientNotes) ? visitType : $"{visitType} — {patientNotes.Trim()}"
        });
        await _unitOfWork.SaveChangesAsync();

        return RedirectToAction(nameof(Appointments), new { tab = "Upcoming" });
    }

    [HttpGet]
    public async Task<IActionResult> Schedule(DateOnly? weekStart = null)
    {
        var (user, doctor, _) = await GetCurrentDoctorContextAsync();
        if (user == null) return Challenge();
        if (doctor == null) return NotFound("Doctor profile not found for this account.");

        var today = DateOnly.FromDateTime(DateTime.Today);
        var startDay = weekStart ?? today;
        var endDay = startDay.AddDays(6);

        var appointments = (await _unitOfWork.Repository<Appointment>()
            .FindAsync(a =>
                a.DoctorId == doctor.Id &&
                a.Status != "Cancelled" &&
                DateOnly.FromDateTime(a.AppointmentDate) >= startDay &&
                DateOnly.FromDateTime(a.AppointmentDate) <= endDay)).ToList();

        var days = new List<DoctorScheduleDayViewModel>();
        for (var d = startDay; d <= endDay; d = d.AddDays(1))
        {
            var periods = await _availabilityProvider.GetWorkingPeriodsAsync(doctor.Id, d);
            days.Add(new DoctorScheduleDayViewModel
            {
                Date = d,
                DayLabel = d.ToDateTime(TimeOnly.MinValue).ToString("dddd", CultureInfo.InvariantCulture),
                DateLabel = d.ToDateTime(TimeOnly.MinValue).ToString("MMM dd, yyyy", CultureInfo.InvariantCulture),
                IsToday = d == today,
                BookedCount = appointments.Count(a => DateOnly.FromDateTime(a.AppointmentDate) == d),
                Shifts = periods.OrderBy(p => p.Start).Select(p => new DoctorScheduleShiftViewModel { Start = p.Start, End = p.End }).ToList()
            });
        }

        return View(new DoctorScheduleViewModel
        {
            WeekStart = startDay,
            ActiveDaysCount = days.Count(d => d.Shifts.Count > 0),
            TotalShiftsCount = days.Sum(d => d.Shifts.Count),
            WeeklyBookedCount = appointments.Count,
            Days = days
        });
    }

    private async Task<List<DoctorPatientRowViewModel>> BuildPatientRowsAsync(int doctorId)
    {
        var patients = await _medicalRecordService.GetDoctorPatientsAsync(doctorId);
        var appointmentsByPatient = (await _unitOfWork.Repository<Appointment>()
            .FindAsync(a => a.DoctorId == doctorId && a.Status != "Cancelled"))
            .GroupBy(a => a.PatientId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var today = DateTime.Today;
        var rows = new List<DoctorPatientRowViewModel>();

        foreach (var p in patients)
        {
            var history = await _medicalRecordService.GetPatientHistoryForDoctorAsync(doctorId, p.Id);
            var pApps = appointmentsByPatient.GetValueOrDefault(p.Id, new List<Appointment>());

            var lastVisitDate = pApps
                .Where(a => a.AppointmentDate.Date <= today)
                .OrderByDescending(a => a.AppointmentDate.Date)
                .ThenByDescending(a => a.StartTime)
                .Select(a => (DateTime?)a.AppointmentDate.Date)
                .FirstOrDefault()
                ?? history.Records.OrderByDescending(r => r.CreatedAt).Select(r => (DateTime?)r.CreatedAt.Date).FirstOrDefault();

            var nextVisitDate = pApps
                .Where(a => a.AppointmentDate.Date >= today && a.Status != "Completed")
                .OrderBy(a => a.AppointmentDate.Date)
                .ThenBy(a => a.StartTime)
                .Select(a => (DateTime?)a.AppointmentDate.Date)
                .FirstOrDefault();

            var latestRecord = history.Records.OrderByDescending(r => r.CreatedAt).FirstOrDefault();
            var condition = !string.IsNullOrWhiteSpace(latestRecord?.Diagnosis)
                ? latestRecord.Diagnosis
                : (!string.IsNullOrWhiteSpace(latestRecord?.Symptoms)
                    ? latestRecord.Symptoms
                    : (!string.IsNullOrWhiteSpace(p.MedicalHistory) ? p.MedicalHistory : "General Consultation"));

            var combinedText = $"{condition} {p.Allergies} {p.MedicalHistory}".ToLowerInvariant();
            var status = combinedText.Contains("critical") || combinedText.Contains("emergency") || combinedText.Contains("heart failure") || combinedText.Contains("acute")
                ? "Critical"
                : ((nextVisitDate.HasValue && (nextVisitDate.Value - today).TotalDays <= 7) || !string.IsNullOrWhiteSpace(p.Allergies)
                    ? "Monitoring"
                    : "Stable");

            rows.Add(new DoctorPatientRowViewModel
            {
                PatientId = p.Id,
                PatientCode = $"#PT-{p.Id:D5}",
                FullName = string.IsNullOrWhiteSpace(p.User?.FullName) ? $"Patient #{p.Id}" : p.User.FullName,
                Email = p.User?.Email,
                Condition = condition,
                Allergies = p.Allergies,
                MedicalHistory = p.MedicalHistory,
                LastVisitDate = lastVisitDate,
                NextVisitDate = nextVisitDate,
                Status = status,
                RecordsCount = history.Records.Count,
                PrescriptionsCount = history.Prescriptions.Count,
                DocumentsCount = history.Documents.Count
            });
        }

        return rows;
    }
}
}