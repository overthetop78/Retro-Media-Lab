using System.IO;
using RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

namespace RetroMediaLab.Chips.Tests.Controllers.Hitachi.SMPC;

public sealed class SmpcRtcTests
{
    [Fact]
    public void LeapDayAndFractionsSurviveWarmReset()
    {
        var chip = new SmpcTestBus().Create();
        chip.Execute(500000);
        chip.Reset();
        chip.Execute(500000);
        SmpcTestBus.Status(chip);
        Assert.Equal(0x29, SmpcTestBus.Output(chip, 4));
        Assert.Equal(0, SmpcTestBus.Output(chip, 5));
        Assert.Equal(0, SmpcTestBus.Output(chip, 7));
    }

    [Fact]
    public void SetTimePreservesElapsedTimeAfterCommit()
    {
        var chip = new SmpcTestBus().Create();
        byte[] date = [0x20, 0x24, 0x11, 0x01, 0x12, 0, 0];
        for (int i = 0; i < date.Length; i++) chip.WriteByte((uint)(1 + i * 2), date[i]);
        SmpcTestBus.Issue(chip, SmpcCommand.SetTime, 500118);
        chip.Execute(500000);
        SmpcTestBus.Status(chip);
        Assert.Equal(1, SmpcTestBus.Output(chip, 7));
    }

    [Fact]
    public void SmemSurvivesWarmReset()
    {
        var chip = new SmpcTestBus().Create();
        for (int i = 0; i < 4; i++) chip.WriteByte((uint)(1 + i * 2), (byte)(i + 1));
        SmpcTestBus.Issue(chip, SmpcCommand.SetSmem, 82);
        chip.Reset(); SmpcTestBus.Status(chip);
        for (int i = 0; i < 4; i++) Assert.Equal(i + 1, SmpcTestBus.Output(chip, 12 + i));
    }
    [Fact]
    public void ColdResetClearsSteAndSetTimeCapturesItsParameters()
    {
        var chip = new SmpcTestBus().Create(); chip.ColdReset(); SmpcTestBus.Status(chip);
        Assert.Equal(0, SmpcTestBus.Output(chip, 0) & 0x80);
        byte[] date = [0x20,0x24,0x11,1,0x12,0,0];
        for(int i=0;i<date.Length;i++) chip.WriteByte((uint)(i*2+1),date[i]);
        chip.WriteByte(0x1F,(byte)SmpcCommand.SetTime);
        chip.WriteByte(1,0x99); chip.Execute(118); chip.Reset(); SmpcTestBus.Status(chip);
        Assert.Equal(0x80, SmpcTestBus.Output(chip,0) & 0x80);
        Assert.Equal(0x20,SmpcTestBus.Output(chip,1));
    }

    [Theory]
    [InlineData(2023,2,28,0x23,3,1)]
    [InlineData(2024,12,31,0x25,1,1)]
    public void CalendarCrossesMonthAndYear(int year,int month,int day,int expectedYear,int expectedMonth,int expectedDay)
    {
        var chip = new Smpc(new SmpcTestBus(),SmpcRegion.Europe,new DateTime(year,month,day,23,59,59));
        chip.Execute(1000000); SmpcTestBus.Status(chip);
        Assert.Equal(expectedYear,SmpcTestBus.Output(chip,2));
        Assert.Equal(expectedMonth,SmpcTestBus.Output(chip,3)&15);
        Assert.Equal(expectedDay,SmpcTestBus.Output(chip,4));
    }

    [Fact]
    public void TwoInstancesKeepIndependentCalendars()
    {
        var a = new SmpcTestBus().Create(); var b = new SmpcTestBus().Create();
        a.Execute(1000000); SmpcTestBus.Status(a); SmpcTestBus.Status(b);
        Assert.Equal(0,SmpcTestBus.Output(a,7)); Assert.Equal(0x59,SmpcTestBus.Output(b,7));
    }
}
