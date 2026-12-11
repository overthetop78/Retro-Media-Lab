using System.Buffers.Binary;
using RetroMediaLab.Chips.Controllers.Sega.Holly;
using HollyChip = RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;

namespace RetroMediaLab.Chips.Tests.Controllers.Sega.Holly;

public sealed unsafe class HollyPvrDmaTests
{
    private const uint Source = 0x0c001000;
    private const uint Destination = 0x04002000;
    private const uint Length = 64;
    private const uint Operation = 0x8201;
    private const uint PvrCompletion = 1u << (int)HollyInterruptId.PvrDma;
    private const uint PvrOverrun = 1u << ((int)HollyInterruptId.PvrDmaOverrun & 0xff);

    [Theory]
    [InlineData(0x0c001000u, 0x67025050u)]
    [InlineData(0x0d001000u, 0x67024040u)]
    public void RamOutsideTheProtectedWindowRaisesOverrunWithoutCopy(uint source, uint protection)
    {
        using var machine = Create();
        new Span<byte>(machine.Host.GetMemoryPointer(source, Length), (int)Length).Fill(0xab);
        machine.Chip.Write(HollyChip.SB_PDSTAR_addr, source);
        machine.Chip.Write(HollyChip.SB_PDAPRO_addr, protection);
        machine.Chip.Write(HollyChip.SB_PDEN_addr, 1);
        machine.Chip.Write(HollyChip.SB_PDST_addr, 1);
        Assert.Equal(PvrOverrun, machine.Chip.SB_ISTERR & PvrOverrun);
        Assert.Equal(0u, machine.Chip.SB_ISTERR & (1u << ((int)HollyInterruptId.PvrDmaInvalidAddress & 0xff)));
        Assert.Equal(0u, machine.Host.Read32WithoutMmu(Destination));
        Assert.Equal(0u, machine.Chip.SB_PDST);
    }

    [Fact]
    public void DisabledPvrDmaCannotCopyOrComplete()
    {
        using var machine = Create();
        machine.Chip.Write(HollyChip.SB_PDST_addr, 1);
        Assert.Equal(0u, machine.Host.Read32WithoutMmu(Destination));
        Assert.Equal(0u, machine.Chip.SB_ISTNRM & PvrCompletion);
        Assert.Equal(0u, machine.Chip.SB_PDST);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PvrStartsFromTheSelectedTrigger(bool hardware)
    {
        using var machine = Create();
        new Span<byte>(machine.Host.GetMemoryPointer(Source, Length), (int)Length).Fill(0xab);
        machine.Chip.Write(HollyChip.SB_PDEN_addr, 1);
        if (hardware)
        {
            machine.Chip.Write(HollyChip.SB_PDTSEL_addr, 1);
            machine.Chip.Write(HollyChip.SB_PDTNRM_addr, 1u << (int)HollyInterruptId.ScanInt1);
            machine.Chip.Write(HollyChip.SB_PDST_addr, 1);
            Assert.Equal(0u, machine.Chip.SB_ISTNRM & PvrCompletion);
            machine.Chip.Interrupts.RaiseInterrupt(HollyInterruptId.ScanInt1);
        }
        else machine.Chip.Write(HollyChip.SB_PDST_addr, 1);
        Assert.Equal(0xababababu, machine.Host.Read32WithoutMmu(Destination));
        Assert.Equal(PvrCompletion, machine.Chip.SB_ISTNRM & PvrCompletion);
        Assert.Equal(Source + Length, machine.Chip.SB_PDSTARD);
        Assert.Equal(Destination + Length, machine.Chip.SB_PDSTAPD);
        Assert.Equal(Length, machine.Chip.SB_PDLEND);
        Assert.Equal(0u, machine.Chip.SB_PDST);
    }

    [Fact]
    public void PvrOverrunDoesNotCopyEvenThePermittedPrefix()
    {
        using var machine = Create();
        machine.Chip.Write(HollyChip.SB_PDAPRO_addr, 0x67024040);
        machine.Chip.Write(HollyChip.SB_PDSTAR_addr, 0x0c0fffe0);
        machine.Chip.Write(HollyChip.SB_PDEN_addr, 1);
        machine.Chip.Write(HollyChip.SB_PDST_addr, 1);
        Assert.Equal(0u, machine.Host.Read32WithoutMmu(Destination));
        Assert.Equal(PvrOverrun, machine.Chip.SB_ISTERR & PvrOverrun);
        Assert.Equal(0u, machine.Chip.SB_PDLEND);
        Assert.Equal(0u, machine.Chip.SB_ISTNRM & PvrCompletion);
    }

    [Fact]
    public void StoppedChannel2DoesNotConsumeDataFromALateCallback()
    {
        using var machine = Create();
        machine.Host.Registers[8] = Source;
        machine.Chip.SB_C2DLEN = Length;
        Assert.Equal(0, machine.Host.Channel2Service!(0, 10, int.MaxValue, 0));
        Assert.Equal(Source, machine.Host.Registers[8]);
        Assert.Equal(Length, machine.Chip.SB_C2DLEN);
    }

    [Fact]
    public void NegativeJitterCannotTurnIntoAHugeBurstCount()
    {
        using var machine = Create();
        machine.Host.Registers[8] = Source;
        machine.Host.Registers[10] = Length / 32;
        machine.Chip.Write(HollyChip.SB_C2DLEN_addr, Length);
        machine.Chip.Write(HollyChip.SB_C2DST_addr, 1);
        machine.Host.Channel2Service!(0, 10, -1, 0);
        Assert.Equal(Source + 32, machine.Host.Registers[8]);
        Assert.Equal(32u, machine.Chip.SB_C2DLEN);
        Assert.Equal(1u, machine.Host.Registers[10]);
        Assert.Equal(10, machine.Host.Requests[machine.Host.Channel2ScheduleId]);
    }

    [Fact]
    public void NonBurstRemainderIsNotConsumedOrReportedComplete()
    {
        using var machine = Create();
        machine.Host.Registers[8] = Source;
        machine.Host.Registers[10] = 2;
        machine.Chip.SB_C2DLEN = 33;
        machine.Chip.Write(HollyChip.SB_C2DST_addr, 1);
        machine.Host.Channel2Service!(0, 10, 0, 0);
        Assert.Equal(1u, machine.Chip.SB_C2DLEN);
        machine.Host.Channel2Service!(0, 10, 0, 0);
        Assert.Equal(1u, machine.Chip.SB_C2DLEN);
        Assert.Equal(Source + 32, machine.Host.Registers[8]);
        Assert.Equal(0u, machine.Host.Registers[11] & 2);
        Assert.NotEqual(0u, machine.Host.Registers[16] & 4);
    }

    [Fact]
    public void ResetAndTerminationDoNotUnregisterTheBorrowedCpuEvent()
    {
        using var machine = Create();
        int id = machine.Host.Channel2ScheduleId;
        machine.Host.Events[id] = (_, _, _, _) => 0;
        machine.Host.Channel2StopRequested = true;
        machine.Chip.SB_C2DST = 1;
        machine.Chip.Reset(false);
        Assert.Equal(-1, machine.Host.Requests[id]);
        Assert.False(machine.Host.Channel2StopRequested);
        Assert.Equal(0u, machine.Chip.SB_C2DST);
        machine.Chip.Dispose();
        Assert.True(machine.Host.Events.ContainsKey(id));
        Assert.Null(machine.Host.Channel2Service);
    }

    private static HollyTestContext Create()
    {
        var machine = new HollyTestContext();
        bool ready = false;
        try
        {
            machine.Chip.Initialize();
            machine.Chip.Reset(true);
            machine.Host.Registers[16] = Operation;
            machine.Chip.Write(HollyChip.SB_PDAPRO_addr, 0x6702407f);
            machine.Chip.Write(HollyChip.SB_PDSTAR_addr, Source);
            machine.Chip.Write(HollyChip.SB_PDSTAP_addr, Destination);
            machine.Chip.Write(HollyChip.SB_PDLEN_addr, Length);
            ready = true;
            return machine;
        }
        finally { if (!ready) machine.Dispose(); }
    }
}
