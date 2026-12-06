using Xunit;

namespace HabitManager.Tests;

public class HabitTests
{
    private const string UserId = "user-1";
    private const string ValidName = "Yoga";
    private const string NewName = "Reading";
    private const string NewNote = "Every evening";
    private const int MaxNameLength = 100;

    private static readonly DateTime Monday = new(2026, 11, 16);
    private static readonly DateTime Tuesday = new(2026, 11, 17);

    private static Habit CreateHabit(WeekDays days = WeekDays.All, string name = ValidName)
        => new(UserId, name, Frequency.Daily, string.Empty, days);


    [Fact]
    public void Constructor_ValidArguments_CreatesActiveHabit()
    {
        var habit = CreateHabit();
        Assert.Equal(HabitStatus.Active, habit.Status);
    }

    [Fact]
    public void Constructor_NoDaysSpecified_SchedulesAllDays()
    {
        var habit = new Habit(UserId, ValidName, Frequency.Daily);
        Assert.Equal(WeekDays.All, habit.ScheduledDays);
    }

    [Fact]
    public void Constructor_NullNote_StoresEmptyNote()
    {
        var habit = new Habit(UserId, ValidName, Frequency.Daily, null!);
        Assert.Equal(string.Empty, habit.Note);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_BlankName_ThrowsArgumentException(string name)
    {
        Assert.Throws<ArgumentException>(() => CreateHabit(name: name));
    }

    [Fact]
    public void Constructor_NameLongerThanMaximum_ThrowsArgumentException()
    {
        var tooLongName = new string('a', MaxNameLength + 1);
        Assert.Throws<ArgumentException>(() => CreateHabit(name: tooLongName));
    }

    [Fact]
    public void Constructor_NameOfMaximumLength_KeepsName()
    {
        var maxLengthName = new string('a', MaxNameLength);
        var habit = CreateHabit(name: maxLengthName);
        Assert.Equal(maxLengthName, habit.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_BlankUserId_ThrowsArgumentException(string userId)
    {
        Assert.Throws<ArgumentException>(() => new Habit(userId, ValidName, Frequency.Daily));
    }

    [Theory]
    [InlineData(WeekDays.None)]
    [InlineData((WeekDays)128)]
    public void Constructor_InvalidDays_ThrowsArgumentException(WeekDays days)
    {
        Assert.Throws<ArgumentException>(() => CreateHabit(days));
    }


    [Theory]
    [InlineData(0, true)]   // pirmdiena
    [InlineData(1, false)]  // otrdiena
    [InlineData(2, true)]   // trešdiena
    [InlineData(3, false)]  // ceturtdiena
    [InlineData(4, true)]   // piektdiena
    [InlineData(5, false)]  // sestdiena
    [InlineData(6, false)]  // svētdiena
    public void IsScheduledOn_MondayWednesdayFridaySchedule_MatchesOnlyScheduledDays(int daysAfterMonday, bool expected)
    {
        var habit = CreateHabit(WeekDays.Monday | WeekDays.Wednesday | WeekDays.Friday);
        var actual = habit.IsScheduledOn(Monday.AddDays(daysAfterMonday));
        Assert.Equal(expected, actual);
    }


    [Fact]
    public void MarkCompleted_ScheduledDay_RecordsCompletionForThatDate()
    {
        var habit = CreateHabit();
        var completion = habit.MarkCompleted(Monday);
        Assert.Equal(Monday, completion.Date);
    }

    [Fact]
    public void MarkCompleted_ScheduledDay_MarksDateAsCompleted()
    {
        var habit = CreateHabit();
        habit.MarkCompleted(Monday);
        Assert.True(habit.IsCompletedOn(Monday));
    }

    [Fact]
    public void MarkCompleted_DateWithTimeOfDay_StoresDateWithoutTime()
    {
        var habit = CreateHabit();
        var completion = habit.MarkCompleted(Monday.AddHours(15));
        Assert.Equal(Monday, completion.Date);
    }

    [Fact]
    public void MarkCompleted_ArchivedHabit_ThrowsInvalidOperationException()
    {
        var habit = CreateHabit();
        habit.Archive();
        Assert.Throws<InvalidOperationException>(() => habit.MarkCompleted(Monday));
    }

    [Fact]
    public void MarkCompleted_SameDateTwice_ThrowsInvalidOperationException()
    {
        var habit = CreateHabit();
        habit.MarkCompleted(Monday);
        Assert.Throws<InvalidOperationException>(() => habit.MarkCompleted(Monday));
    }

    [Fact]
    public void MarkCompleted_DayOutsideSchedule_ThrowsInvalidOperationException()
    {
        var habit = CreateHabit(WeekDays.Monday);
        Assert.Throws<InvalidOperationException>(() => habit.MarkCompleted(Tuesday));
    }


    [Fact]
    public void Update_ValidValues_ReplacesAllEditableFields()
    {
        var habit = CreateHabit();
        habit.Update(NewName, NewNote, Frequency.Weekly, WeekDays.Weekend);
        Assert.Equal(NewName, habit.Name);
        Assert.Equal(NewNote, habit.Note);
        Assert.Equal(Frequency.Weekly, habit.HabitFrequency);
        Assert.Equal(WeekDays.Weekend, habit.ScheduledDays);
    }

    [Fact]
    public void Update_InvalidName_LeavesHabitUnchanged()
    {
        var habit = CreateHabit(WeekDays.Monday);
        Assert.Throws<ArgumentException>(() => habit.Update(string.Empty, NewNote, Frequency.Monthly, WeekDays.Friday));
        Assert.Equal(ValidName, habit.Name);
        Assert.Equal(WeekDays.Monday, habit.ScheduledDays);
    }

    [Fact]
    public void Update_NoDaysSelected_ThrowsArgumentException()
    {
        var habit = CreateHabit();
        Assert.Throws<ArgumentException>(() => habit.Update(NewName, NewNote, Frequency.Daily, WeekDays.None));
    }

    [Fact]
    public void Update_ArchivedHabit_ThrowsInvalidOperationException()
    {
        var habit = CreateHabit();
        habit.Archive();
        Assert.Throws<InvalidOperationException>(() => habit.Update(NewName, NewNote, Frequency.Daily, WeekDays.All));
    }

    [Fact]
    public void Archive_ActiveHabit_SetsArchivedStatus()
    {
        var habit = CreateHabit();
        habit.Archive();
        Assert.Equal(HabitStatus.Archived, habit.Status);
    }

    [Fact]
    public void Archive_ActiveHabit_DisablesEditing()
    {
        var habit = CreateHabit();
        habit.Archive();
        Assert.False(habit.CanEdit);
    }

    [Fact]
    public void Restore_ArchivedHabit_SetsActiveStatus()
    {
        var habit = CreateHabit();
        habit.Archive();
        habit.Restore();
        Assert.Equal(HabitStatus.Active, habit.Status);
    }

    [Fact]
    public void CanCompleteToday_ActiveHabitNotYetCompleted_ReturnsTrue()
    {
        var habit = CreateHabit(WeekDays.All);
        Assert.True(habit.CanCompleteToday);
    }

    [Fact]
    public void CanCompleteToday_AlreadyCompletedToday_ReturnsFalse()
    {
        var habit = CreateHabit(WeekDays.All);
        habit.MarkCompleted(DateTime.Today);
        Assert.False(habit.CanCompleteToday);
    }

    [Fact]
    public void CanCompleteToday_ArchivedHabit_ReturnsFalse()
    {
        var habit = CreateHabit(WeekDays.All);
        habit.Archive();
        Assert.False(habit.CanCompleteToday);
    }
}
