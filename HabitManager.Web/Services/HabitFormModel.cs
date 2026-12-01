using System.ComponentModel.DataAnnotations;
using HabitManager.Shared;

namespace HabitManager.Web.Services;

public class HabitFormModel
{
    [Required(ErrorMessage = "Ievadi ieraduma nosaukumu.")]
    [StringLength(100, ErrorMessage = "Nosaukums nedrīkst pārsniegt 100 simbolus.")]
    public string Name { get; set; } = string.Empty;

    public string Note { get; set; } = string.Empty;

    public Frequency Frequency { get; set; } = Frequency.Daily;

    public WeekDays ScheduledDays { get; set; } = WeekDays.All;

    public static HabitFormModel From(HabitDto habit) => new()
    {
        Name = habit.Name,
        Note = habit.Note,
        Frequency = habit.Frequency,
        ScheduledDays = habit.ScheduledDays
    };

    public CreateHabitRequest ToCreateRequest() => new()
    {
        Name = Name,
        Note = Note ?? string.Empty,
        Frequency = Frequency,
        ScheduledDays = ScheduledDays
    };

    public UpdateHabitRequest ToUpdateRequest() => new()
    {
        Name = Name,
        Note = Note ?? string.Empty,
        Frequency = Frequency,
        ScheduledDays = ScheduledDays
    };
}
