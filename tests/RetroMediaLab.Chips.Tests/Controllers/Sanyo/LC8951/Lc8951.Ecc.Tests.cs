using static RetroMediaLab.Chips.Tests.Controllers.Sanyo.Lc8951SectorFixture;

namespace RetroMediaLab.Chips.Tests.Controllers.Sanyo;

public sealed class Lc8951EccTests
{
    [Theory]
    [InlineData(0, 1)]
    [InlineData(0, 2)]
    [InlineData(1, 1)]
    [InlineData(1, 2)]
    public void CorrectsDataEdcAndBothParityAreasBeforePublishingCrc(int profile, int format)
    {
        byte[] expected = Sector(format);
        foreach (int position in new[] { 24, 85, 86, 87, 2063, 2064, 2072, 2076, 2162, 2247, 2248, 2351 })
        {
            var rig = new Rig(profile, format); rig.Bus.Sector[position] ^= 0x5d;
            rig.Input(); rig.Finish();
            Assert.Equal(expected, rig.Output());
            Assert.NotEqual(0, rig.Chip.ReadRegister(12) & 0x80);
            Assert.NotEqual(0, rig.Chip.ReadRegister(15) & 0x20);
            Assert.Equal(0, rig.Chip.ReadRegister(12) & 1);
        }
    }

    [Fact]
    public void Mode2VirtualHeaderDoesNotOverwriteRecordedBytes()
    {
        var rig = new Rig(format: 2); rig.Bus.Sector[12] ^= 0x55;
        byte[] expected = (byte[])rig.Bus.Sector.Clone();
        rig.Input(); rig.Finish();
        Assert.Equal(expected, rig.Output());
        Assert.NotEqual(0, rig.Chip.ReadRegister(12) & 0x80);
        Assert.Equal(0, rig.Chip.ReadRegister(15) & 0x20);
    }

    [Fact]
    public void CircularRamUsesWaAndPublishesTheMinutesAddress()
    {
        var rig = new Rig();
        rig.Chip.WriteRegister(8, 0xac); rig.Chip.WriteRegister(9, 0x3f);
        rig.Bus.Sector[2351] ^= 0x55;
        rig.Input(); rig.Finish();
        Assert.Equal(Sector(1), rig.Output());
        Assert.Equal(0x3fb8, rig.Chip.ReadRegister(8) | (rig.Chip.ReadRegister(9) << 8));
    }
}
