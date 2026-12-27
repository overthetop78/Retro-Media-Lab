using Aic250WriteEncoder = RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Write.Services.Aic250WriteEncoder;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Write.Constants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Contracts;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Interfaces;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Constants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Services;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Constants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Services;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Interfaces;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Enums;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000.Services;

namespace RetroMediaLab.Tests.Emulation.AcornEmu.Machines.BbcMicro.Common.Hardware.Winchester.ACB4000;

public sealed class Acb4000MfmWriteEncoderTests
{
    [Fact]
    public void EveryByteAndBothPreviousBitsMatchMfmEncodingAfterThreeBits()
    {
        for (var previousBit = 0; previousBit < 2; previousBit++)
            for (var value = 0; value <= byte.MaxValue; value++)
            {
                var encoder = new Aic250WriteEncoder();
                encoder.ClockBit(previousBit != 0, false);
                var previous = previousBit != 0;
                var expected = Acb4000MfmEncoding.Encode((byte)value, ref previous);
                Assert.Equal(expected, EncodeByte(encoder, (byte)value));
            }
    }

    [Fact]
    public void FirmwareWamPulseCreatesTheMissingClockA1()
    {
        var encoder = new Aic250WriteEncoder();
        Assert.Equal(Aic250MfmConstants.MissingClockA1,
            EncodeByte(encoder, Acb4000FieldConstants.SyncByte, Acb4000AicFirmwareConstants.InitialWriteAddressMark));
    }



    [Theory]
    [InlineData(Aic010SequencerConstants.AddressMark)]
    [InlineData(Aic010SequencerConstants.EnableBitRing)]
    [InlineData(Aic010SequencerConstants.AddressMark | Aic010SequencerConstants.EnableBitRing)]
    public void ProgrammableWamIsLimitedToTheAddressMarkState(byte countType)
    {
        var aic = new Aic010(new Buffer());
        var configuration = Acb4000FirmwareTestAccess.CreateFirmwareEcc();
        uint taps = configuration.Polynomial >> 1;
        for (int register = 0x74; register <= 0x77; register++, taps >>= 8)
            aic.Ecc.WritePolynomial(register, (byte)taps);
        aic.Ecc.WriteControl(configuration.Control);
        var seq = aic.Sequencer;
        seq.TryWriteProgram(Aic010SequencerConstants.RamBase, Aic010SequencerConstants.StopState);
        seq.TryWriteProgram((byte)(Aic010SequencerConstants.RamBase + Aic010SequencerConstants.ColumnStride),
            Aic010SequencerConstants.SetWriteGate);
        seq.TryWriteProgram((byte)(Aic010SequencerConstants.RamBase + 2 * Aic010SequencerConstants.ColumnStride),
            countType);
        aic.TryWrite(Aic010RegisterConstants.WriteAddressMark, 1 << 4);
        seq.Start(0);
        for (var bit = 0; bit < 8; bit++)
        {
            seq.ClockBit(false);
            Assert.Equal(bit == 4, aic.WriteAddressMarkOutput);
        }
        seq.ClockBit(false);
        Assert.False(aic.WriteAddressMarkOutput);
        seq.Reset();
        Assert.False(aic.WriteAddressMarkOutput);
    }

    private static ushort EncodeByte(Aic250WriteEncoder encoder, byte value, byte mark = 0)
    {
        ushort result = 0;
        for (var bit = 0; bit < 8 + Aic250WriteEncoderConstants.DelayBits; bit++)
        {
            var pair = encoder.ClockBit(bit < 8 && (value & (1 << (7 - bit))) != 0,
                bit < 8 && (mark & (1 << bit)) != 0);
            if (bit >= Aic250WriteEncoderConstants.DelayBits) result = (ushort)((result << 2) | pair);
        }
        return result;
    }

    private sealed class Buffer : IAic010SequencerBus
    {
        // This fixture supplies complete, unclocked cycles only. It never grants a clocked request.
        public void ConfigureClockedTransfers(bool enabled)
        {
            if (enabled) throw new NotSupportedException("This fixture has no RAM clock source.");
        }
        public void RequestBufferRead() => throw new InvalidOperationException("Unexpected clocked read.");
        public bool TryCompleteBufferRead(out byte value) { value = 0; return false; }
        public void RequestBufferWrite(byte value) => throw new InvalidOperationException("Unexpected clocked write.");
        public bool TryCompleteBufferWrite() => false;
        public void CancelBufferTransfers() { }

        public byte ReadBuffer() => 0;
        public void WriteBuffer(byte value) { }
    }
}
