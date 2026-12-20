using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelB;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;
using Via6522Constants = RetroMediaLab.Chips.IO.MOS.MCS6500.Chip6522.Constants.Via6522Constants;

namespace RetroMediaLab.Tests.Emulation;

public sealed class AcornEmuViaClockTests
{
    [Theory]
    [InlineData(0xfe40, Via6522Constants.Timer1Low, Via6522Constants.Timer1Interrupt)]
    [InlineData(0xfe60, Via6522Constants.Timer1Low, Via6522Constants.Timer1Interrupt)]
    [InlineData(0xfe40, Via6522Constants.Timer2Low, Via6522Constants.Timer2Interrupt)]
    [InlineData(0xfe60, Via6522Constants.Timer2Low, Via6522Constants.Timer2Interrupt)]
    public void BothViasPublishTheirTimerTimeoutAtTheNextOneMhzLeadingEdge(int start, int counter, byte flag)
    {
        var board = new BbcMicroModelBBoard(new byte[16384], new byte[16384], 32768, expandedIo: true);
        try
        {
            var tick = board.Cpu.Cycles;
            board.Write((ushort)(start + Via6522Constants.Enable), (byte)(Via6522Constants.InterruptSummary | flag));
            board.Write((ushort)(start + counter), 0);
            // CPU cycles and board cycles start together. Align the bus write with a falling 1 MHz edge.
            if ((tick & 1) == 0) { board.Tick(); board.Read(0); tick++; }
            board.Tick();
            board.Write((ushort)(start + counter + 1), 0);
            Assert.Equal(0, board.Read((ushort)(start + Via6522Constants.Flags)) & flag);

            board.Tick(); // Rising edge +0.5 us: no timeout yet.
            board.Read(0);
            Assert.Equal(0, board.Read((ushort)(start + Via6522Constants.Flags)) & flag);
            board.Tick(); // Falling edge +1 us: counter underflows after the bus access.
            Assert.Equal(0, board.Read((ushort)(start + Via6522Constants.Flags)) & flag);
            Assert.Equal(0, board.Read((ushort)(start + Via6522Constants.Flags)) & flag);
            board.Tick(); // Rising edge +1.5 us: IRQ is now visible.
            board.Read(0);
            Assert.Equal(flag, board.Read((ushort)(start + Via6522Constants.Flags)) & flag);
            Assert.True(board.Irq);
        }
        finally { board.Reset(true); }
    }
}
