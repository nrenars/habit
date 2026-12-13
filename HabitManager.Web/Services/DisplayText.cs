using HabitManager.Shared;

namespace HabitManager.Web.Services;

public static class DisplayText
{
    public static readonly IReadOnlyList<(WeekDays Day, string Short)> DayOptions =
    [
        (WeekDays.Monday, "Mon"),
        (WeekDays.Tuesday, "Tue"),
        (WeekDays.Wednesday, "Wed"),
        (WeekDays.Thursday, "Thu"),
        (WeekDays.Friday, "Fri"),
        (WeekDays.Saturday, "Sat"),
        (WeekDays.Sunday, "Sun")
    ];

    public static string DaysName(WeekDays days) => days switch
    {
        WeekDays.All => "Every day",
        WeekDays.Workdays => "Weekdays",
        WeekDays.Weekend => "Weekend",
        _ => string.Join(", ", DayOptions.Where(o => days.HasFlag(o.Day)).Select(o => o.Short))
    };

    public static string FrequencyName(Frequency frequency) => frequency switch
    {
        Frequency.Daily => "Daily",
        Frequency.Weekly => "Weekly",
        Frequency.Monthly => "Monthly",
        _ => frequency.ToString()
    };

    public static string StatusName(HabitStatus status) => status switch
    {
        HabitStatus.Active => "Active",
        HabitStatus.Archived => "Archived",
        _ => status.ToString()
    };
}