namespace MediCare.Web.Models; // match your project namespace

public class DoctorScheduleShiftViewModel
{
    public TimeSpan Start { get; set; }
    public TimeSpan End { get; set; }
}

public class DoctorScheduleDayViewModel
{
    public DateOnly Date { get; set; }
    public string DayLabel { get; set; } = string.Empty;
    public string DateLabel { get; set; } = string.Empty;
    public bool IsToday { get; set; }
    public int BookedCount { get; set; }
    public List<DoctorScheduleShiftViewModel> Shifts { get; set; } = new();
}

public class DoctorScheduleViewModel
{
    public DateOnly WeekStart { get; set; }
    public int ActiveDaysCount { get; set; }
    public int TotalShiftsCount { get; set; }
    public int WeeklyBookedCount { get; set; }
    public List<DoctorScheduleDayViewModel> Days { get; set; } = new();
}
