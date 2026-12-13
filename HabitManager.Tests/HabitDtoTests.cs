using HabitManager.Shared;
using Xunit;

namespace HabitManager.Tests;

public class HabitDtoTests
{
    [Fact]
    public void IsArchived_ArchivedStatus_ReturnsTrue()
    {
        var dto = new HabitDto { Status = HabitStatus.Archived };
        Assert.True(dto.IsArchived);
    }

    [Fact]
    public void CanEdit_ArchivedStatus_ReturnsFalse()
    {
        var dto = new HabitDto { Status = HabitStatus.Archived };
        Assert.False(dto.CanEdit);
    }

    [Fact]
    public void CanEdit_ActiveStatus_ReturnsTrue()
    {
        var dto = new HabitDto { Status = HabitStatus.Active };
        Assert.True(dto.CanEdit);
    }
}
