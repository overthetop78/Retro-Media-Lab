using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Contracts;
using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants;
using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums;
using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

namespace RetroMediaLab.Chips.Tests.Controllers.WesternDigital.WD177x;

public sealed class InterruptTests
{
    [Theory]
    [InlineData(Wd177xModel.Wd1770)]
    [InlineData(Wd177xModel.Wd1772)]
    public void ImmediateInterruptRequiresD0BeforeItCanBeAcknowledged(Wd177xModel model)
    {
        var chip = new Wd177x(model: model);
        chip.Write(Wd177xConstants.StatusCommandRegister, 0xd8);
        Assert.True(chip.Irq);
        chip.Read(Wd177xConstants.StatusCommandRegister);
        Assert.True(chip.Irq);
        chip.SetBus(true, true, Wd177xConstants.StatusCommandRegister);
        chip.SetBus(false, true, Wd177xConstants.StatusCommandRegister);
        Assert.True(chip.Irq);
        chip.Write(Wd177xConstants.TrackRegister, 5);
        Assert.True(chip.Irq);
        chip.Write(Wd177xConstants.StatusCommandRegister, 0x58);
        Assert.True(chip.Irq);
        chip.Write(Wd177xConstants.StatusCommandRegister, 0xd0);
        Assert.False(chip.Irq);
        Assert.False(chip.Active);
    }

    [Theory]
    [InlineData(Wd177xModel.Wd1770)]
    [InlineData(Wd177xModel.Wd1772)]
    public void AnInterruptedTypeTwoCommandKeepsItsStatusInterpretation(Wd177xModel model)
    {
        var chip = new Wd177x(model: model);
        chip.SetTrackZero(true);
        chip.Write(Wd177xConstants.StatusCommandRegister, 0x88);
        chip.Write(Wd177xConstants.StatusCommandRegister, 0xd0);
        Assert.Equal(0, chip.Read(Wd177xConstants.StatusCommandRegister) & Wd177xConstants.TrackZeroStatus);
        chip.Write(Wd177xConstants.StatusCommandRegister, 0xd0);
        Assert.NotEqual(0, chip.Read(Wd177xConstants.StatusCommandRegister) & Wd177xConstants.TrackZeroStatus);
    }

    [Theory]
    [InlineData(Wd177xModel.Wd1770)]
    [InlineData(Wd177xModel.Wd1772)]
    public void StatusBusReadAcknowledgesOnlyWhenTheCycleEnds(Wd177xModel model)
    {
        var chip = new Wd177x(model: model);
        chip.Write(Wd177xConstants.StatusCommandRegister, 0xd4);
        chip.SetIndex(true);
        Assert.True(chip.Irq);
        chip.SetBus(true, true, Wd177xConstants.StatusCommandRegister);
        Assert.True(chip.Irq);
        chip.SetBus(true, true, Wd177xConstants.StatusCommandRegister);
        Assert.True(chip.Irq);
        chip.SetBus(false, true, Wd177xConstants.StatusCommandRegister);
        Assert.False(chip.Irq);
    }

    [Theory]
    [InlineData(Wd177xModel.Wd1770, 0xd1)]
    [InlineData(Wd177xModel.Wd1770, 0xd2)]
    [InlineData(Wd177xModel.Wd1770, 0xd3)]
    [InlineData(Wd177xModel.Wd1772, 0xd1)]
    [InlineData(Wd177xModel.Wd1772, 0xd2)]
    [InlineData(Wd177xModel.Wd1772, 0xd3)]
    public void ReservedReadyConditionsDoNotGenerateAnInterrupt(Wd177xModel model, byte command)
    {
        var chip = new Wd177x(model: model);
        chip.Write(Wd177xConstants.StatusCommandRegister, command);
        chip.Advance(Wd177xConstants.SiliconClock);
        Assert.False(chip.Irq);
    }
}
