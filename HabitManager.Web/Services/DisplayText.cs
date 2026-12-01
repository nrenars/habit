using HabitManager.Shared;

namespace HabitManager.Web.Services;

public static class DisplayText
{
    public static readonly IReadOnlyList<(WeekDays Day, string Short)> DayOptions =
    [
        (WeekDays.Monday, "Pr"),
        (WeekDays.Tuesday, "Ot"),
        (WeekDays.Wednesday, "Tr"),
        (WeekDays.Thursday, "Ce"),
        (WeekDays.Friday, "Pk"),
        (WeekDays.Saturday, "Se"),
        (WeekDays.Sunday, "Sv")
    ];

    public static string DaysName(WeekDays days) => days switch
    {
        WeekDays.All => "Katru dienu",
        WeekDays.Workdays => "Darba dienas",
        WeekDays.Weekend => "Nedēļas nogale",
        _ => string.Join(", ", DayOptions.Where(o => days.HasFlag(o.Day)).Select(o => o.Short))
    };

    public static string FrequencyName(Frequency frequency) => frequency switch
    {
        Frequency.Daily => "Ikdienas",
        Frequency.Weekly => "Iknedēļas",
        Frequency.Monthly => "Ikmēneša",
        _ => frequency.ToString()
    };

    public static string StatusName(HabitStatus status) => status switch
    {
        HabitStatus.Active => "Aktīvs",
        HabitStatus.Archived => "Arhivēts",
        _ => status.ToString()
    };
}
