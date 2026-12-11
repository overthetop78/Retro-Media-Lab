using static RetroMediaLab.Chips.Tests.Controllers.Sanyo.Lc8951SectorFixture;

namespace RetroMediaLab.Chips.Tests.Controllers.Sanyo;

public sealed class Lc8951SerialTimingTests
{
    [Fact]
    public void ProtectedSyncContinuesWhenTheNextRecordedSyncIsDamaged()
    {
        var rig = new Rig(control0: 0x84);
        rig.Transmit(Sector(1)); rig.Finish();
        byte[] damaged = Sector(1); damaged[2] ^= 0x55;
        rig.Transmit(damaged); rig.Finish();
        Assert.Equal(2u, rig.Chip.SerialSectorCount);
        Assert.Equal(damaged, rig.Output());
        Assert.NotEqual(0, rig.Chip.ReadRegister(12) & 0x20);
        Assert.Equal(0, rig.Chip.ReadRegister(12) & 0x80);
    }

    [Theory]
    [InlineData(-1, 0x08, 0)]
    [InlineData(10, 0, 0x40)]
    public void LrckDurationsReportShortAndLongWordsWithoutCpuCyclePolling(int extra, int status0, int status3)
    {
        var rig = new Rig(); byte[] raw = Sector(1);
        rig.Transmit(raw[..400]); rig.Bus.Cycle += extra; rig.Transmit(raw[400..]); rig.Finish();
        Assert.Equal(status0, rig.Chip.ReadRegister(12) & 0x08);
        Assert.Equal(status3, rig.Chip.ReadRegister(15) & 0x40);
        Assert.Equal(extra < 0 ? 0 : 0x80, rig.Chip.ReadRegister(12) & 0x80);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void SubheaderSelectsTheUnflaggedCopyAndReportsOnlyDoubleErasures(bool both)
    {
        var rig = new Rig(format: 2, control0: 0x80, control1: 0xd9);
        byte[] raw = Sector(2); raw[16] ^= 0x55;
        rig.Transmit(raw, both ? [16, 20] : [16]);
        Assert.Equal(raw[20], rig.Chip.ReadRegister(4));
        Assert.Equal(both ? 8 : 0, rig.Chip.ReadRegister(13) & 8);
    }

    [Fact]
    public void DisablingBothSyncSourcesPreventsSectorDecoding()
    {
        var rig = new Rig(control1: 0x10);
        rig.Transmit(Sector(1)); rig.Finish();
        Assert.Equal(0u, rig.Chip.SerialSectorCount);
        Assert.Equal(0, rig.Bus.Interrupts);
    }
}
