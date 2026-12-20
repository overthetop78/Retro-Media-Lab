using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Contracts;
using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants;
using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums;
using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

namespace RetroMediaLab.Chips.Tests.Controllers.WesternDigital.WD177x;

public sealed class OutputNotificationTests
{
    private readonly record struct Outputs(bool Motor, bool Step, bool Direction, bool Gate,
        bool Active, bool Reading, bool Writing, bool Density);

    private static Outputs ReadOutputs(Wd177x chip) => new(chip.Motor, chip.Step, chip.Direction,
        chip.WriteGate, chip.Active, chip.Reading, chip.Writing, chip.DoubleDensity);

    [Theory]
    [InlineData(Wd177xModel.Wd1770)]
    [InlineData(Wd177xModel.Wd1772)]
    public void NotificationsAlwaysCarryANewOutputState(Wd177xModel model)
    {
        var chip = new Wd177x(model);
        var previous = ReadOutputs(chip);
        var notifications = 0;
        chip.DriveSignalsChanged += () =>
        {
            var current = ReadOutputs(chip);
            Assert.NotEqual(previous, current);
            previous = current;
            ++notifications;
        };
        chip.Reset();
        chip.Reset();
        Assert.Equal(0, notifications);
        chip.Write(Wd177xConstants.StatusCommandRegister, 0xd0);
        var afterInterrupt = notifications;
        chip.Write(Wd177xConstants.StatusCommandRegister, 0xd0);
        Assert.Equal(afterInterrupt, notifications);
        chip.Reset();
        var afterReset = notifications;
        chip.Reset();
        Assert.Equal(afterReset, notifications);
        chip.DoubleDensity = !chip.DoubleDensity;
        Assert.Equal(afterReset + 1, notifications);
        chip.DoubleDensity = chip.DoubleDensity;
        Assert.Equal(afterReset + 1, notifications);
        Assert.Equal(ReadOutputs(chip), previous);
    }

    [Theory]
    [InlineData(Wd177xModel.Wd1770)]
    [InlineData(Wd177xModel.Wd1772)]
    public void SpinUpCompletionPublishesDirectionBeforeTheStep(Wd177xModel model)
    {
        var chip = new Wd177x(model);
        var edges = new List<Outputs>();
        chip.DriveSignalsChanged += () => edges.Add(ReadOutputs(chip));
        chip.Write(Wd177xConstants.StatusCommandRegister, 0x40);
        for (var index = 0; index < Wd177xConstants.SpinUpIndexes; ++index)
        {
            chip.SetIndex(false);
            chip.SetIndex(true);
        }
        Assert.True(chip.Direction);
        Assert.False(chip.Step);
        Assert.True(edges[^1].Direction);
        Assert.False(edges[^1].Step);
        chip.AdvanceTo(chip.ClockCount + 1);
        Assert.Equal(ReadOutputs(chip), edges[^1]);
    }
}
