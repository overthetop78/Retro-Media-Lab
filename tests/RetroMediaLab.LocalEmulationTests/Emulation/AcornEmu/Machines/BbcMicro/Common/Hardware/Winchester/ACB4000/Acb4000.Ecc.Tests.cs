using Aic010Ecc = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Ecc.Services.Aic010Ecc;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Interfaces;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Interfaces;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Services;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Constants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Services;
namespace RetroMediaLab.Tests.Emulation.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000;

public sealed class Acb4000EccIntegrationTests
{
    [Theory]
    [InlineData(0x41044185u)]
    [InlineData(0x04c11db7u)]
    public void PhysicalReadChannelFeedsTheSameProgrammableEccRegisters(uint polynomial)
    {
        var ecc = Create(polynomial);
        var channel = new Acb4000ReadChannelReference(ecc);
        var record = new byte[262];
        Acb4000FieldCodec.WriteData(record, Enumerable.Range(0, 256).Select(index => (byte)index).ToArray(), polynomial);
        FeedRecord(channel, record);
        Assert.True(channel.IntegrityValid);
        Assert.True(ecc.CheckPassed);
        record[17] ^= 0x08;
        FeedRecord(channel, record);
        Assert.False(channel.IntegrityValid);
        Assert.False(ecc.CheckPassed);
        Assert.Equal(Acb4000ErrorCheck.Compute(record, polynomial), ReadFull(ecc));
    }

    [Fact]
    public void SharedRegistersCannotBeBypassedByASecondFixedPolynomialCheck()
    {
        var ecc = Create(0x04c11db7);
        var channel = new Acb4000ReadChannelReference(ecc);
        var record = new byte[262];
        Acb4000FieldCodec.WriteData(record, new byte[256]);
        FeedRecord(channel, record);
        Assert.False(channel.IntegrityValid);
        Assert.False(ecc.CheckPassed);
    }

    private static void FeedRecord(Acb4000ReadChannelReference channel, byte[] record)
    {
        var words = new ushort[record.Length];
        var previous = false;
        Acb4000MfmEncoding.WriteField(record, words, ref previous);
        foreach (var word in words)
            for (var bit = 15; bit >= 0; bit--) channel.Feed((word & (1 << bit)) != 0);
    }

    private static Aic010Ecc Create(uint polynomial)
    {
        var ecc = new Aic010Ecc();
        var taps = polynomial >> 1;
        for (var register = 0x74; register <= 0x77; register++, taps >>= 8)
            ecc.WritePolynomial(register, (byte)taps);
        ecc.WriteControl(0xc0);
        return ecc;
    }

    private static uint ReadFull(Aic010Ecc ecc)
    {
        ecc.WriteControl(0xc4);
        uint result = 0;
        for (var index = 0; index < 4; index++)
        {
            result = (result << 8) | ecc.ReadHighSyndrome();
            for (var shift = 0; shift < 8; shift++)
            {
                ecc.WriteControl(0xc6);
                Assert.True(ecc.TryClockReference(false, false));
            }
        }
        return result;
    }
}
