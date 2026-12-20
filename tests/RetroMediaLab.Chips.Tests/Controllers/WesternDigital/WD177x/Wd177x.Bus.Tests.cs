using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Contracts;
using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Constants;
using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums;
using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

namespace RetroMediaLab.Chips.Tests.Controllers.WesternDigital.WD177x;

public sealed class BusTests
{
    [Theory]
    [InlineData(Wd177xModel.Wd1770)]
    [InlineData(Wd177xModel.Wd1772)]
    public void UnselectedBusHasNoEffectsAndDoesNotDriveDal(Wd177xModel model)
    {
        var chip = new Wd177x(model: model);
        chip.SetBus(false, false, Wd177xConstants.TrackRegister, 0x91);
        chip.SetBus(false, true, Wd177xConstants.TrackRegister);
        Assert.Null(chip.BusData);
        Assert.Equal(0, chip.Read(Wd177xConstants.TrackRegister));
    }

    [Theory]
    [InlineData(Wd177xModel.Wd1770, Wd177xConstants.TrackRegister)]
    [InlineData(Wd177xModel.Wd1770, Wd177xConstants.SectorRegister)]
    [InlineData(Wd177xModel.Wd1770, Wd177xConstants.DataRegister)]
    [InlineData(Wd177xModel.Wd1772, Wd177xConstants.TrackRegister)]
    [InlineData(Wd177xModel.Wd1772, Wd177xConstants.SectorRegister)]
    [InlineData(Wd177xModel.Wd1772, Wd177xConstants.DataRegister)]
    public void WriteSamplesLastDataAtTheEndOfTheSelectedCycle(Wd177xModel model, int register)
    {
        var chip = new Wd177x(model: model);
        var original = chip.Read(register);
        chip.SetBus(true, false, register, 0x21);
        chip.SetBus(true, false, register, 0xb6);
        Assert.Null(chip.BusData);
        Assert.Equal(original, chip.Read(register));
        chip.SetBus(false, false, register);
        Assert.Equal(0xb6, chip.Read(register));
        chip.SetBus(true, true, register);
        Assert.Equal((byte)0xb6, chip.BusData);
        chip.SetBus(false, true, register);
        Assert.Null(chip.BusData);
    }

    [Theory]
    [InlineData(Wd177xModel.Wd1770)]
    [InlineData(Wd177xModel.Wd1772)]
    public void SwitchingToReadCompletesThePreviousWrite(Wd177xModel model)
    {
        var chip = new Wd177x(model: model);
        chip.SetBus(true, false, Wd177xConstants.TrackRegister, 0x73);
        chip.SetBus(true, true, Wd177xConstants.TrackRegister);
        Assert.Equal((byte)0x73, chip.BusData);
    }

    [Theory]
    [InlineData(Wd177xModel.Wd1770)]
    [InlineData(Wd177xModel.Wd1772)]
    public void ResetDiscardsAnUnfinishedBusWrite(Wd177xModel model)
    {
        var chip = new Wd177x(model: model);
        chip.SetBus(true, false, Wd177xConstants.TrackRegister, 0x73);
        chip.Reset();
        chip.SetBus(false, false, Wd177xConstants.TrackRegister);
        Assert.Equal(0, chip.Read(Wd177xConstants.TrackRegister));
        Assert.Null(chip.BusData);
    }

    [Theory]
    [InlineData(Wd177xModel.Wd1770)]
    [InlineData(Wd177xModel.Wd1772)]
    public void BusyProtectsTrackAndSectorThroughBothAccessPaths(Wd177xModel model)
    {
        var chip = new Wd177x(model: model);
        chip.Write(Wd177xConstants.TrackRegister, 7);
        chip.Write(Wd177xConstants.SectorRegister, 9);
        chip.Write(Wd177xConstants.StatusCommandRegister, 0x88);
        Assert.True(chip.Active);
        chip.SetBus(true, false, Wd177xConstants.TrackRegister, 0x73);
        chip.SetBus(false, false, Wd177xConstants.TrackRegister);
        chip.Write(Wd177xConstants.SectorRegister, 0x52);
        Assert.Equal(7, chip.Read(Wd177xConstants.TrackRegister));
        Assert.Equal(9, chip.Read(Wd177xConstants.SectorRegister));
    }
}
