namespace MediCare.Web.Models;

public class PatientDashboardViewModel
{
    public string FirstName { get; set; } = "Patient";
    public string FullName { get; set; } = "Patient";
    public string LocationLabel { get; set; } = "MediCare Clinic";

    // Top 4 KPI Cards
    public string UpcomingSummaryTitle { get; set; } = "No upcoming";
    public string UpcomingSummarySubtitle { get; set; } = "Book a visit anytime";
    public int ActivePrescriptionsCount { get; set; }
    public string PrescriptionsSubtitle { get; set; } = "No active refills";
    public int LabResultsCount { get; set; }
    public string LabResultsSubtitle { get; set; } = "No recent lab reports";
    public string MedicalRecordsStatus { get; set; } = "No records yet";
    public string MedicalRecordsSubtitle { get; set; } = "Awaiting first visit";

    // Appointment History Table
    public List<AppointmentHistoryItemViewModel> AppointmentHistory { get; set; } = new();

    // Right Column Modules
    public List<TodayMedicationItemViewModel> TodaysMedications { get; set; } = new();
}

public class AppointmentHistoryItemViewModel
{
    public int AppointmentId { get; set; }
    public DateTime Date { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string SpecialtyName { get; set; } = "General";
    public string StatusText { get; set; } = "Completed";
}

public class TodayMedicationItemViewModel
{
    public int PrescriptionItemId { get; set; }
    public string MedicationName { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public string TimeOrStatusLabel { get; set; } = string.Empty;
    public bool IsTaken { get; set; }
}