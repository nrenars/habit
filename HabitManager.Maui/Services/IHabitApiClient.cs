using HabitManager.Shared;
namespace HabitManager.Maui.Services;

public interface IHabitApiClient
{
    Task<List<HabitDto>> GetHabitsAsync(bool includeArchived = false);
    Task<HabitDto> GetHabitAsync(Guid id);
    Task<HabitDto> CreateHabitAsync(CreateHabitRequest request);
    Task<HabitDto> UpdateHabitAsync(Guid id, UpdateHabitRequest request);
    Task<HabitDto> ArchiveHabitAsync(Guid id);
    Task<HabitDto> RestoreHabitAsync(Guid id);
    Task<HabitCompletionDto> CompleteHabitAsync(Guid id, DateTime? date = null);
    Task<List<HabitCompletionDto>> GetCompletionsAsync(Guid id);
}
