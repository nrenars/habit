using TestData;
using Xunit;

namespace HabitManager.Tests;

public class TestDataFactoryTests
{
    private static List<Habit> CreateTestHabits()
    {
        var factory = new TestDataFactoryList();
        factory.CreateTestData();
        return factory.GetTestData().ToList();
    }

    [Fact]
    public void CreateTestData_Always_ReturnsHabitsOfMoreThanOneUser()
    {
        var habits = CreateTestHabits();
        var userCount = habits.Select(h => h.UserId).Distinct().Count();
        Assert.True(userCount > 1);
    }

    [Fact]
    public void CreateTestData_Always_ContainsArchivedHabit()
    {
        var habits = CreateTestHabits();
        Assert.Contains(habits, h => h.IsArchived());
    }

    [Fact]
    public void CreateTestData_Always_ContainsHabitWithSpecificWeekdays()
    {
        var habits = CreateTestHabits();
        Assert.Contains(habits, h => h.ScheduledDays != WeekDays.All);
    }

    [Fact]
    public void CreateTestData_Always_ContainsHabitWithCompletionHistory()
    {
        var habits = CreateTestHabits();
        Assert.Contains(habits, h => h.Completions.Count > 0);
    }

    [Fact]
    public void CreateTestData_Always_CompletionsFallOnScheduledDaysOnly()
    {
        var habits = CreateTestHabits();
        Assert.All(habits, habit => Assert.All(habit.Completions, completion => Assert.True(habit.IsScheduledOn(completion.Date))));
    }

    [Fact]
    public void CreateTestData_Always_GivesEveryHabitUniqueId()
    {
        var habits = CreateTestHabits();
        var distinctIdCount = habits.Select(h => h.Id).Distinct().Count();
        Assert.Equal(habits.Count, distinctIdCount);
    }
}
