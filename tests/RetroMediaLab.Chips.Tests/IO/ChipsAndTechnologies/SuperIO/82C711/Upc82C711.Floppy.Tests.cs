using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Services;

namespace RetroMediaLab.Chips.Tests.IO.ChipsAndTechnologies.SuperIO.Chip82C711;

public sealed class Upc82C711FloppyTests
{
    private static Upc82C711 Device(bool driveTypeHigh = false) => new(_ => 0x38, (_, _) => { }, driveTypeHigh);

    [Theory]
    [InlineData(false, 0, 500000)]
    [InlineData(false, 1, 250000)]
    [InlineData(true, 1, 300000)]
    [InlineData(false, 2, 250000)]
    [InlineData(true, 2, 250000)]
    [InlineData(false, 3, 1000000)]
    public void DataRateFollowsCcrAndDriveType(bool type, int control, int rate)
    {
        var device = Device(type);
        device.Write(0x3f7, (byte)control);
        Assert.Equal((Upd765DataRate)rate, device.Floppy.DataRate);
    }

    [Fact]
    public void BusUsesTheCmosCoreAndIgnoresWritesToStatus()
    {
        var device = Device();
        device.Write(0x3f2, 0x0c);
        device.Advance(1000);
        device.Write(0x3f4, 0x10);
        Assert.Equal(0x80, device.Read(0x3f4) & 0xf0);
        device.Write(0x3f5, 0x10);
        device.Advance(1000);
        Assert.Equal(0x90, device.Read(0x3f5));
    }

    [Fact]
    public void DriveSelectionAndMotorBitsAreExternalToCommandUnit()
    {
        int observed = -1;
        var device = new Upc82C711(unit => { observed = unit; return 0x38; }, (_, _) => { });
        device.Write(0x3f2, 0xa5);
        Assert.Equal(1, device.SelectedDrive);
        Assert.False(device.MotorEnabled(0)); Assert.True(device.MotorEnabled(1));
        Assert.False(device.MotorEnabled(2)); Assert.True(device.MotorEnabled(3));
        device.Write(0x3f5, 4); device.Advance(1000);
        device.Write(0x3f5, 2); device.Advance(1000);
        Assert.Equal(1, observed);
    }

    [Fact]
    public void HostResetPreservesConfigurationAndPowerOnClearsIt()
    {
        var device = Device();
        device.Write(0x3f0, 0x55); device.Write(0x3f0, 0x55);
        device.Write(0x3f0, 3); device.Write(0x3f1, 0x63);
        device.Reset();
        Assert.Equal(0x63, device.Read(0x3f1));
        device.PowerOn();
        device.Write(0x3f0, 0x55); device.Write(0x3f0, 0x55); device.Write(0x3f0, 3);
        Assert.Equal(0, device.Read(0x3f1));
    }

    [Fact]
    public void DiskChangeOnlyDrivesBitSeven()
    {
        var device = Device();
        device.ReadPeripheral = (_, _) => 0x35;
        device.DiskChanged = _ => true;
        Assert.Equal(0xb5, device.Read(0x3f7));
        device.DiskChanged = _ => false;
        Assert.Equal(0x35, device.Read(0x3f7));
    }

    [Fact]
    public void CompositeContextRestoresSilentlyAcrossDifferentCurrentLengths()
    {
        var device = Device();
        device.Write(0x3f2, 0x1c); device.Advance(100000);
        byte[] expected = device.SaveContext();
        device.Reset();
        int changes = 0;
        device.DriveControlChanged = () => changes++;
        device.FloppyInterruptChanged = _ => changes++;
        device.FloppyDataRequestChanged = _ => changes++;
        Assert.True(device.CanLoadContext(expected));
        device.LoadContext(expected);
        Assert.Equal(0, changes);
        Assert.Equal(expected, device.SaveContext());
        byte[] invalid = (byte[])expected.Clone(); invalid[5] = 4;
        Assert.False(device.CanLoadContext(invalid));
        Assert.Throws<ArgumentException>(() => device.LoadContext(invalid));
        Assert.Equal(expected, device.SaveContext());
        for (int length = 0; length < 20; length++) Assert.False(device.CanLoadContext(expected.AsSpan(0, length)));
    }

    [Fact]
    public void DmaTerminalCountRequiresAcknowledgeAndDorEnable()
    {
        var device = Device();
        device.Write(0x3f2, 4);
        byte[] before = device.Floppy.SaveContext();
        device.SetDmaBus(true, false, false, true);
        Assert.Equal(before, device.Floppy.SaveContext());
        device.Write(0x3f2, 12);
        before = device.Floppy.SaveContext();
        device.SetDmaBus(false, false, false, true);
        Assert.Equal(before, device.Floppy.SaveContext());
        device.SetDmaBus(true, false, false, true);
        Assert.NotEqual(before, device.Floppy.SaveContext());
    }
    [Fact]
    public void DorMasksInterruptWithoutAcknowledgingTheCore()
    {
        var device=Device();var levels=new List<bool>();device.FloppyInterruptChanged=levels.Add;
        device.Write(0x3f2,4);device.Advance(100000);
        Assert.True(device.Floppy.Irq);Assert.False(device.FloppyInterrupt);Assert.Empty(levels);
        device.Write(0x3f2,12);Assert.True(device.FloppyInterrupt);
        device.Write(0x3f2,4);device.Write(0x3f2,4);
        Assert.Equal(new[]{true,false},levels);Assert.True(device.Floppy.Irq);
    }

    [Fact]
    public void ResetFromInterruptDoesNotResumeOldDorWrite()
    {
        var device=Device();device.Write(0x3f2,4);device.Advance(100000);
        int driveNotifications=0;
        device.DriveControlChanged=()=>driveNotifications++;
        device.FloppyInterruptChanged=active=>{if(active)device.Reset();};
        device.Write(0x3f2,0x1c);
        Assert.Equal(0,device.DriveControl);Assert.False(device.FloppyInterrupt);
        Assert.Equal(1,driveNotifications);
    }

    [Theory]
    [InlineData(false, 0, 3)]
    [InlineData(true, 1, 5)]
    [InlineData(false, 1, 6)]
    [InlineData(false, 2, 6)]
    [InlineData(false, 3, 3)]
    public void CrystalPrescalerPreservesRegisterDeadlineAndFraction(bool driveType, int rate, int divider)
    {
        var device=Device(driveType);device.Write(0x3f2,4);device.Write(0x3f7,(byte)rate);
        Assert.Equal(24_000_000/divider,device.FloppyClockFrequency);
        device.Write(0x3f5,0x10);
        // A result is readable after the same 96 NEC clocks at each prescaler setting.
        device.Advance(1);byte[] saved=device.SaveContext();long deadline=device.NextEventTicks;
        Assert.True(deadline>0);
        device.Advance(96*divider-2);Assert.Equal(0,device.Read(0x3f4)&0x80);
        device.Advance(1);Assert.NotEqual(0,device.Read(0x3f4)&0x80);
        Assert.Equal(0x90,device.Read(0x3f5));
        byte[] expected=device.SaveContext();
        device.LoadContext(saved);Assert.Equal(deadline,device.NextEventTicks);
        for(int i=1;i<96*divider;i++)device.Advance(1);
        Assert.Equal(0x90,device.Read(0x3f5));
        Assert.Equal(expected,device.SaveContext());
    }


    [Theory]
    [InlineData(false, false, 125, 125, 125, 63)]
    [InlineData(false, true, 125, 250, 250, 83)]
    [InlineData(true, false, 125, 208, 125, 83)]
    [InlineData(true, true, 125, 208, 250, 83)]
    public void PrecompensationFollowsFixedPinsAndRateTable(bool driveType, bool alternate,
        int rate0, int rate1, int rate2, int rate3)
    {
        var device = new Upc82C711(_ => 0x38, (_, _) => { }, driveType, alternate);
        int[] expected = [rate0, rate1, rate2, rate3];
        for (byte rate = 0; rate < 4; rate++)
        {
            device.Write(0x3f7, rate);
            Assert.Equal(expected[rate], device.WritePrecompensationNanoseconds);
            byte[] state = device.SaveContext();
            Assert.True(device.CanLoadContext(state));
            var other = new Upc82C711(_ => 0x38, (_, _) => { }, driveType, !alternate);
            Assert.False(other.CanLoadContext(state));
        }
    }
}
