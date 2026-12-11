using static RetroMediaLab.Chips.Tests.Controllers.Sanyo.Lc8951SectorFixture;

namespace RetroMediaLab.Chips.Tests.Controllers.Sanyo;

public sealed class Lc8951EdcTests
{
    [Theory]
    [InlineData(0, 1)] [InlineData(0, 2)] [InlineData(0, 3)]
    [InlineData(1, 1)] [InlineData(1, 2)] [InlineData(1, 3)]
    public void WriteOnlyChecksActualEdcWithoutCorrectingTheSector(int profile, int format)
    {
        var rig = new Rig(profile, format, control0: 0x84);
        rig.Input(); rig.Finish(); Assert.NotEqual(0, rig.Chip.ReadRegister(12) & 0x80);
        rig.Chip.ReadRegister(15);
        rig.Bus.Sector[100] ^= 0x55;
        byte[] expected = (byte[])rig.Bus.Sector.Clone();
        rig.Input(); rig.Finish();
        Assert.Equal(0, rig.Chip.ReadRegister(12) & 0x80);
        Assert.Equal(expected, rig.Output());
    }

    [Fact]
    public void Form2HasNoReedSolomonCorrectionAndMissingEdcIsNotReplaced()
    {
        var rig = new Rig(format: 3);
        rig.Bus.Sector.AsSpan(2348, 4).Clear();
        byte[] expected = (byte[])rig.Bus.Sector.Clone();
        rig.Input(); rig.Finish();
        Assert.Equal(expected, rig.Output());
        Assert.Equal(0, rig.Chip.ReadRegister(12) & 0x80);
        Assert.Equal(0, rig.Chip.ReadRegister(15) & 0x20);
        Assert.True(rig.Chip.CanLoadContext(rig.Save()));
    }

    [Fact]
    public void DisabledCorrectionWritesDoNotRepairDamagedBytes()
    {
        var rig = new Rig(control1: 0xc0); rig.Bus.Sector[100] ^= 0x55;
        byte[] expected = (byte[])rig.Bus.Sector.Clone();
        rig.Input(); rig.Finish();
        Assert.Equal(expected, rig.Output());
        Assert.Equal(0, rig.Chip.ReadRegister(12) & 0x80);
    }
}
