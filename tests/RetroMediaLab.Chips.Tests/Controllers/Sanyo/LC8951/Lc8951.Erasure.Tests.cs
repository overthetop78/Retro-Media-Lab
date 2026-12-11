using static RetroMediaLab.Chips.Tests.Controllers.Sanyo.Lc8951SectorFixture;

namespace RetroMediaLab.Chips.Tests.Controllers.Sanyo;

public sealed class Lc8951ErasureTests
{
    [Theory]
    [InlineData(0)] [InlineData(1)]
    public void TwoC2ErasuresInOneQWordAreCorrectedAndCleared(int profile)
    {
        var rig = new Rig(profile, control0: 0x8e);
        byte[] wire = Sector(1); wire[98] ^= 0x31; wire[186] ^= 0xa7;
        rig.Transmit(wire, 98, 186); rig.Finish();
        Assert.Equal(Sector(1), rig.Output());
        Assert.NotEqual(0, rig.Chip.ReadRegister(12) & 0x80);
        Assert.Equal(0, rig.Chip.ReadRegister(12) & 2);
    }

    [Fact]
    public void ThreeErasuresAreNotInventedOrCleared()
    {
        var rig = new Rig(control0: 0x8e);
        byte[] wire = Sector(1);
        foreach (int position in new[] { 98, 186, 274 }) wire[position] ^= 0x55;
        rig.Transmit(wire, 98, 186, 274); rig.Finish();
        Assert.Equal(wire, rig.Output());
        Assert.Equal(0, rig.Chip.ReadRegister(12) & 0x80);
        Assert.NotEqual(0, rig.Chip.ReadRegister(12) & 2);
        Assert.NotEqual(0, rig.Chip.ReadRegister(12) & 1);
    }
}
