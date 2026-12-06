using HabitManager.Application;
using HabitManager.Shared;
using Moq;
using Xunit;

namespace HabitManager.Tests;

public class HabitServiceTests
{
    private const string UserId = "user-1";
    private const string OtherUserId = "user-2";
    private const string HabitName = "Yoga";
    private const string NewName = "Reading";

    private static readonly DateTime Today = new(2026, 11, 16);

    private static Habit CreateHabit(string userId = UserId, WeekDays days = WeekDays.All, string name = HabitName)
        => new(userId, name, Frequency.Daily, string.Empty, days);

    private static HabitService CreateService(Mock<IHabitRepository> repository)
        => new(repository.Object, new FixedTimeProvider(Today));

    private static Mock<IHabitRepository> RepositoryReturning(params Habit[] habits)
    {
        var repository = new Mock<IHabitRepository>();
        repository.Setup(r => r.GetByUserAsync(UserId)).ReturnsAsync((IReadOnlyList<Habit>)habits);
        foreach (var habit in habits)
            repository.Setup(r => r.GetByIdAsync(habit.Id)).ReturnsAsync(habit);
        return repository;
    }


    [Fact]
    public async Task GetAllAsync_ArchivedHabitExists_ReturnsOnlyActiveByDefault()
    {
        var active = CreateHabit();
        var archived = CreateHabit(name: NewName);
        archived.Archive();
        var service = CreateService(RepositoryReturning(active, archived));
        var result = await service.GetAllAsync(UserId);
        var dto = Assert.Single(result);
        Assert.Equal(active.Id, dto.Id);
    }

    [Fact]
    public async Task GetAllAsync_IncludeArchivedRequested_ReturnsAllHabits()
    {
        var active = CreateHabit();
        var archived = CreateHabit(name: NewName);
        archived.Archive();
        var service = CreateService(RepositoryReturning(active, archived));
        var result = await service.GetAllAsync(UserId, includeArchived: true);
        Assert.Equal(2, result.Count);
    }


    [Fact]
    public async Task GetAsync_HabitExists_ReturnsThatHabit()
    {
        var habit = CreateHabit();
        var service = CreateService(RepositoryReturning(habit));
        var result = await service.GetAsync(UserId, habit.Id);
        Assert.Equal(habit.Id, result.Id);
    }

    [Fact]
    public async Task GetAsync_HabitDoesNotExist_ThrowsNotFoundException()
    {
        var unknownId = Guid.NewGuid();
        var repository = new Mock<IHabitRepository>();
        repository.Setup(r => r.GetByIdAsync(unknownId)).ReturnsAsync((Habit?)null);
        var service = CreateService(repository);
        await Assert.ThrowsAsync<NotFoundException>(() => service.GetAsync(UserId, unknownId));
    }

    [Fact]
    public async Task GetAsync_HabitBelongsToOtherUser_ThrowsNotFoundException()
    {
        var habitOfOtherUser = CreateHabit(OtherUserId);
        var service = CreateService(RepositoryReturning(habitOfOtherUser));
        await Assert.ThrowsAsync<NotFoundException>(() => service.GetAsync(UserId, habitOfOtherUser.Id));
    }


    [Fact]
    public async Task CreateAsync_ValidRequest_SavesHabitForGivenUser()
    {
        var repository = new Mock<IHabitRepository>();
        var service = CreateService(repository);
        var request = new CreateHabitRequest
        {
            Name = HabitName,
            Frequency = Frequency.Daily,
            ScheduledDays = WeekDays.Weekend
        };

        await service.CreateAsync(UserId, request);
        repository.Verify(r => r.AddAsync(It.Is<Habit>(h =>
            h.UserId == UserId &&
            h.Name == HabitName &&
            h.ScheduledDays == WeekDays.Weekend)), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_NameWithSurroundingSpaces_TrimsName()
    {
        var service = CreateService(new Mock<IHabitRepository>());
        var request = new CreateHabitRequest { Name = $"  {HabitName}  ", Frequency = Frequency.Daily };
        var result = await service.CreateAsync(UserId, request);
        Assert.Equal(HabitName, result.Name);
    }

    [Fact]
    public async Task CreateAsync_EmptyName_ThrowsArgumentExceptionAndSavesNothing()
    {
        var repository = new Mock<IHabitRepository>();
        var service = CreateService(repository);
        var request = new CreateHabitRequest { Name = string.Empty, Frequency = Frequency.Daily };
        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateAsync(UserId, request));
        repository.Verify(r => r.AddAsync(It.IsAny<Habit>()), Times.Never);
    }


    [Fact]
    public async Task UpdateAsync_ValidRequest_ReturnsUpdatedHabit()
    {
        var habit = CreateHabit();
        var service = CreateService(RepositoryReturning(habit));
        var request = new UpdateHabitRequest { Name = NewName, Frequency = Frequency.Weekly, ScheduledDays = WeekDays.Monday };
        var result = await service.UpdateAsync(UserId, habit.Id, request);
        Assert.Equal(NewName, result.Name);
    }

    [Fact]
    public async Task UpdateAsync_ValidRequest_SavesChanges()
    {
        var habit = CreateHabit();
        var repository = RepositoryReturning(habit);
        var service = CreateService(repository);
        var request = new UpdateHabitRequest { Name = NewName, Frequency = Frequency.Weekly, ScheduledDays = WeekDays.Monday };
        await service.UpdateAsync(UserId, habit.Id, request);
        repository.Verify(r => r.UpdateAsync(habit), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_ArchivedHabit_ThrowsInvalidOperationAndSavesNothing()
    {
        var habit = CreateHabit();
        habit.Archive();
        var repository = RepositoryReturning(habit);
        var service = CreateService(repository);
        var request = new UpdateHabitRequest { Name = NewName, Frequency = Frequency.Daily, ScheduledDays = WeekDays.All };
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateAsync(UserId, habit.Id, request));
        repository.Verify(r => r.UpdateAsync(It.IsAny<Habit>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_HabitDoesNotExist_ThrowsNotFoundException()
    {
        var service = CreateService(new Mock<IHabitRepository>());
        var request = new UpdateHabitRequest { Name = NewName, Frequency = Frequency.Daily, ScheduledDays = WeekDays.All };
        await Assert.ThrowsAsync<NotFoundException>(() => service.UpdateAsync(UserId, Guid.NewGuid(), request));
    }


    [Fact]
    public async Task ArchiveAsync_ActiveHabit_ReturnsArchivedHabit()
    {
        var habit = CreateHabit();
        var service = CreateService(RepositoryReturning(habit));
        var result = await service.ArchiveAsync(UserId, habit.Id);
        Assert.Equal(HabitStatus.Archived, result.Status);
    }

    [Fact]
    public async Task ArchiveAsync_ActiveHabit_SavesChanges()
    {
        var habit = CreateHabit();
        var repository = RepositoryReturning(habit);
        var service = CreateService(repository);
        await service.ArchiveAsync(UserId, habit.Id);
        repository.Verify(r => r.UpdateAsync(habit), Times.Once);
    }

    [Fact]
    public async Task ArchiveAsync_AlreadyArchivedHabit_DoesNotSaveAgain()
    {
        var habit = CreateHabit();
        habit.Archive();
        var repository = RepositoryReturning(habit);
        var service = CreateService(repository);
        await service.ArchiveAsync(UserId, habit.Id);
        repository.Verify(r => r.UpdateAsync(It.IsAny<Habit>()), Times.Never);
    }


    [Fact]
    public async Task CompleteAsync_NoDateGiven_CompletesHabitForToday()
    {
        var habit = CreateHabit();
        var service = CreateService(RepositoryReturning(habit));
        var completion = await service.CompleteAsync(UserId, habit.Id, null);
        Assert.Equal(Today, completion.Date);
    }

    [Fact]
    public async Task CompleteAsync_PastDateGiven_CompletesHabitForThatDate()
    {
        var habit = CreateHabit();
        var pastDate = Today.AddDays(-2);
        var service = CreateService(RepositoryReturning(habit));
        var completion = await service.CompleteAsync(UserId, habit.Id, pastDate);
        Assert.Equal(pastDate, completion.Date);
    }

    [Fact]
    public async Task CompleteAsync_ValidRequest_SavesChanges()
    {
        var habit = CreateHabit();
        var repository = RepositoryReturning(habit);
        var service = CreateService(repository);
        await service.CompleteAsync(UserId, habit.Id, null);
        repository.Verify(r => r.UpdateAsync(habit), Times.Once);
    }

    [Fact]
    public async Task CompleteAsync_FutureDate_ThrowsArgumentException()
    {
        var habit = CreateHabit();
        var service = CreateService(RepositoryReturning(habit));
        var tomorrow = Today.AddDays(1);
        await Assert.ThrowsAsync<ArgumentException>(() => service.CompleteAsync(UserId, habit.Id, tomorrow));
    }

    [Fact]
    public async Task CompleteAsync_AlreadyCompletedToday_ThrowsInvalidOperationAndSavesNothing()
    {
        var habit = CreateHabit();
        habit.MarkCompleted(Today);
        var repository = RepositoryReturning(habit);
        var service = CreateService(repository);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CompleteAsync(UserId, habit.Id, null));
        repository.Verify(r => r.UpdateAsync(It.IsAny<Habit>()), Times.Never);
    }

    [Fact]
    public async Task CompleteAsync_TodayNotInSchedule_ThrowsInvalidOperationException()
    {
        var habit = CreateHabit(days: WeekDays.Tuesday);
        var service = CreateService(RepositoryReturning(habit));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CompleteAsync(UserId, habit.Id, null));
    }

    [Fact]
    public async Task CompleteAsync_ArchivedHabit_ThrowsInvalidOperationException()
    {
        var habit = CreateHabit();
        habit.Archive();
        var service = CreateService(RepositoryReturning(habit));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CompleteAsync(UserId, habit.Id, null));
    }

    [Fact]
    public async Task CompleteAsync_HabitBelongsToOtherUser_ThrowsNotFoundException()
    {
        var habitOfOtherUser = CreateHabit(OtherUserId);
        var service = CreateService(RepositoryReturning(habitOfOtherUser));
        await Assert.ThrowsAsync<NotFoundException>(() => service.CompleteAsync(UserId, habitOfOtherUser.Id, null));
    }


    [Fact]
    public async Task GetCompletionsAsync_HabitHasCompletions_ReturnsNewestFirst()
    {
        var habit = CreateHabit();
        var older = Today.AddDays(-2);
        habit.MarkCompleted(older);
        habit.MarkCompleted(Today);
        var service = CreateService(RepositoryReturning(habit));
        var result = await service.GetCompletionsAsync(UserId, habit.Id);
        Assert.Equal(new[] { Today, older }, result.Select(c => c.Date));
    }

    [Fact]
    public async Task RestoreAsync_ArchivedHabit_ReturnsActiveHabit()
    {
        var habit = CreateHabit();
        habit.Archive();
        var service = CreateService(RepositoryReturning(habit));
        var result = await service.RestoreAsync(UserId, habit.Id);
        Assert.Equal(HabitStatus.Active, result.Status);
    }

    [Fact]
    public async Task RestoreAsync_ArchivedHabit_SavesChanges()
    {
        var habit = CreateHabit();
        habit.Archive();
        var repository = RepositoryReturning(habit);
        var service = CreateService(repository);
        await service.RestoreAsync(UserId, habit.Id);
        repository.Verify(r => r.UpdateAsync(habit), Times.Once);
    }

    [Fact]
    public async Task RestoreAsync_HabitBelongsToOtherUser_ThrowsNotFoundException()
    {
        var habitOfOtherUser = CreateHabit(OtherUserId);
        habitOfOtherUser.Archive();
        var service = CreateService(RepositoryReturning(habitOfOtherUser));
        await Assert.ThrowsAsync<NotFoundException>(() => service.RestoreAsync(UserId, habitOfOtherUser.Id));
    }
}
