using RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Services;
using C = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Constants.Intel8271Constants;

namespace RetroMediaLab.Chips.Tests.Controllers.Intel.FDC.Chip8271;

public sealed class RegisterTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReadCapturesTheReturnedByteBeforeAnAcknowledgementCallbackResetsIt(bool result)
    {
        var chip = new Intel8271();
        var state = chip.CaptureState() with
        {
            Result = 0x66, Data = 0x5a,
            Status = result ? (byte)0x18 : (byte)0x8c,
            Mode = 0xc1,
            Phase = result ? RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase.Idle : RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase.Read,
            SerialPhase = result ? RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase.Inactive : RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase.Data,
            AwaitingData = !result, DataRequest = !result, SectorSize = 128
        };
        chip.RestoreState(state);
        chip.NmiChanged = high => { if (!high) chip.SetReset(true); };
        Assert.Equal(result ? 0x66 : 0x5a, chip.Read(result ? 1 : 4));
        Assert.True(chip.ResetAsserted);
        Assert.Equal(0, chip.CaptureState().Result); Assert.Equal(0, chip.CaptureState().Data);
    }
    [Theory]
    [InlineData(false, false, false)] [InlineData(false, false, true)]
    [InlineData(false, true, false)] [InlineData(false, true, true)]
    [InlineData(true, false, false)] [InlineData(true, false, true)]
    [InlineData(true, true, false)] [InlineData(true, true, true)]
    public void TransferDirectionAndDackQualificationPreservePendingData(bool nonDma, bool writing, bool pins)
    {
        var chip = new Intel8271();
        chip.RestoreState(chip.CaptureState() with
        {
            Phase = writing ? RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase.Write : RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase.Read,
            SerialPhase = writing ? RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase.Writing : RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase.Data,
            AwaitingData = true, DataRequest = true, Data = 0x5a, SectorSize = 128,
            Mode = nonDma ? (byte)0xc1 : (byte)0xc0, Status = nonDma ? (byte)0x8c : (byte)0x80, SerialRequestTicks = 4
        });
        if (writing)
        {
            Assert.Equal(0x5a, chip.Read(4));
            Assert.Null(chip.ReadBus(false, true, 0));
            chip.SetBus(false, true, false, true, 0); Assert.Null(chip.BusData);
            chip.SetBus(false, false, false, false, 0);
        }
        else
        {
            chip.Write(4, 0xa5); chip.WriteBus(false, true, 0, 0xa5);
            chip.SetBus(false, false, true, true, 0, 0xa5); chip.SetBus(false, false, false, false, 0);
        }
        Assert.True(chip.CaptureState().AwaitingData); Assert.Equal(0x5a, chip.CaptureState().Data);
        _ = chip.Read(1);
        Assert.Equal(nonDma, chip.Nmi);
        Assert.True(chip.CaptureState().AwaitingData);
        if (nonDma)
        {
            if (writing) chip.WriteBus(false, true, 0, 0xa5); else Assert.Null(chip.ReadBus(false, true, 0));
            Assert.True(chip.CaptureState().AwaitingData);
            if (writing) chip.Write(4, 0xa5); else Assert.Equal(0x5a, chip.Read(4));
        }
        else if (pins)
        {
            chip.SetBus(false, !writing, writing, true, 0, 0xa5);
            if (!writing) Assert.Equal((byte?)0x5a, chip.BusData);
            chip.SetBus(false, false, false, false, 0);
        }
        else if (writing) chip.WriteBus(false, true, 0, 0xa5);
        else Assert.Equal((byte?)0x5a, chip.ReadBus(false, true, 0));
        Assert.False(chip.CaptureState().AwaitingData); Assert.False(chip.Nmi);
        Assert.Equal(writing ? 1 : 0, chip.WrittenBytes(0)); Assert.Equal(writing ? 0 : 1, chip.ReadBytes(0));
    }

    [Fact]
    public void UnrequestedDackAndWrongDirectionCannotAcknowledgeAReadDeadline()
    {
        var chip = new Intel8271();
        Assert.Null(chip.ReadBus(false, true, 0)); chip.WriteBus(false, true, 0, 0x5a);
        Assert.Equal(0, chip.CaptureState().Data);
        chip.SetReset(true);
        Assert.Null(chip.ReadBus(true, true, 0)); chip.WriteBus(true, true, 0, 0x5a);
        Assert.Equal(0, chip.CaptureState().Data);
        chip.SetReset(false);
        chip.RestoreState(chip.CaptureState() with
        {
            Phase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271Phase.Read,
            SerialPhase = RetroMediaLab.Chips.Controllers.Intel.FDC.Chip8271.Enums.Intel8271SerialPhase.Data,
            AwaitingData = true, DataRequest = true, Status = 0x80, SerialRequestTicks = 2, SectorSize = 128
        });
        chip.Write(4, 0xa5);
        chip.Tick(); Assert.True(chip.Drq);
        chip.Tick(); Assert.False(chip.Drq); Assert.False(chip.Active);
        Assert.Equal(0x0a, chip.Read(1));
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EveryRegisterAddressKeepsResetAndDataInhibited(bool dma)
    {
        for (int register = 0; register < 8; register++)
        {
            var chip = new Intel8271();
            chip.SetReset(true);
            if (dma) chip.WriteBus(true, true, register, 1);
            else chip.Write(register, 1);
            Assert.True(chip.ResetAsserted);
            Assert.False(chip.Active);
            Assert.False(chip.Drq);
            Assert.Equal(0, chip.CaptureState().Data);
        }
    }
    [Fact]
    public void ResetHasFixedModeBitsAndNoPendingRequest()
    {
        var chip = new Intel8271();
        Assert.Equal(0, chip.Read(0));
        Assert.Equal(0xc0, Special(chip, 0x17));
        Assert.False(chip.Drq);
        Assert.False(chip.Nmi);
    }

    [Theory]
    [InlineData(0, 0xc0)]
    [InlineData(1, 0xc1)]
    [InlineData(2, 0xc2)]
    [InlineData(3, 0xc3)]
    public void ModeFixedBitsSurviveWrites(byte mode, byte expected)
    {
        var chip = new Intel8271();
        Command(chip, 0x3a, 0x17, mode);
        Assert.Equal(expected, Special(chip, 0x17));
    }

    [Theory]
    [InlineData(0x10, 0x12)]
    [InlineData(0x18, 0x1a)]
    public void SpecifyBadTracksLoadsThreeConsecutiveRegisters(byte first, byte track)
    {
        var chip = new Intel8271();
        Command(chip, 0x35, first, 4, 9, 17);
        Assert.Equal(4, Special(chip, first));
        Assert.Equal(9, Special(chip, (byte)(first + 1)));
        Assert.Equal(17, Special(chip, track));
        Assert.Equal(0, chip.Read(0));
    }

    [Fact]
    public void SpecifyTimingIsAlsoReadableAndWritableThroughSpecialRegisters()
    {
        var chip = new Intel8271();
        Command(chip, 0x35, 0x0d, 6, 7, 0xa8);
        Assert.Equal(6, Special(chip, 0x0d));
        Assert.Equal(7, Special(chip, 0x0e));
        Assert.Equal(0xa8, Special(chip, 0x0f));
        Command(chip, 0x3a, 0x0d, 20);
        Assert.Equal(20, Special(chip, 0x0d));
    }

    [Fact]
    public void ResetPinBlocksCommandsAndDmaUntilReleased()
    {
        var chip = new Intel8271();
        chip.Write(2, 1);
        Command(chip, 0x3a, 0x17, 1);
        chip.WriteBus(false, true, 0, 0xa5);
        for (var i = 0; i < 20; i++) chip.Tick();
        Assert.True(chip.ResetAsserted);
        Assert.Equal(0, chip.Read(0));
        Assert.False(chip.Nmi);
        Assert.False(chip.Drq);
        chip.Write(2, 0);
        Assert.False(chip.ResetAsserted);
        Assert.Equal(0xc0, Special(chip, 0x17));
    }

    [Theory]
    [InlineData(2_000_000, 16000)]
    [InlineData(4_000_000, 8000)]
    public void HeadLoadUsesFourMillisecondsAtStandardClockAndEightAtMini(int clock, int ticks)
    {
        var chip = new Intel8271(chipClock: clock);
        chip.SetReady(0, true);
        chip.SetTrackZero(0, true);
        Command(chip, 0x35, 0x0d, 0, 25, 0x11);
        Command(chip, 0x69, 0);
        for (var i = 1; i < ticks; i++) { chip.Tick(); Assert.False(chip.Nmi); }
        chip.Tick();
        Assert.True(chip.Nmi);
        Assert.Equal(0, chip.Read(1));
    }

    [Fact]
    public void BusIsHighImpedanceWithoutChipSelectOrDack()
    {
        var chip = new Intel8271();
        Assert.Null(chip.ReadBus(false, false, 0));
        chip.WriteBus(false, false, 0, 0x2c);
        Assert.Equal(0, chip.Read(0));
        chip.WriteBus(true, false, 0, 0x2c);
        Assert.Equal<byte?>(0xc0, chip.ReadBus(true, false, 0));
        chip.Tick();
        Assert.Equal<byte?>(0x10, chip.ReadBus(true, false, 0));
        Assert.False(chip.Nmi);
    }

    [Fact]
    public void CommandDuringParameterPhaseDoesNotReplaceTheAcceptedCommand()
    {
        var chip = new Intel8271();
        chip.Write(0, 0x3a);
        chip.Write(0, 0x2c);
        chip.Write(1, 0x17);
        chip.Write(1, 1);
        Assert.Equal(0xc1, Special(chip, 0x17));
    }

    private static byte Special(Intel8271 chip, byte address)
    {
        Command(chip, 0x3d, address);
        return chip.Read(1);
    }

    private static void Command(Intel8271 chip, byte command, params byte[] parameters)
    {
        chip.Write(0, command);
        foreach (var parameter in parameters) chip.Write(1, parameter);
    }

}
