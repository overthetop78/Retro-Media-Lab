using RetroMediaLab.Chips.Controllers.Sega.Holly;
using HollyChip = RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;

namespace RetroMediaLab.Chips.Tests.Controllers.Sega.Holly;

public sealed unsafe class HollyG2DmaTests
{
    private const uint Source = 0x0c001000;
    private const uint Destination = 0x00800000;
    private const uint ProtectionUnlocked = 0x4659007f;
    private const uint Length = 256;
    private const uint Completion = 1u << (int)HollyInterruptId.SpuDma;
    private const uint Overrun = 1u << ((int)HollyInterruptId.AicaOverrun & 0xff);
    private const uint ParameterStride = 0x20;
    private const uint DebugStride = 0x10;
    private const uint BurstBytes = 32;

    [Theory]
    [InlineData(HollyChip.SB_ADSUSP_addr, 0x02000000u)]
    [InlineData(HollyChip.SB_E1SUSP_addr, 0x02000000u)]
    [InlineData(HollyChip.SB_E2SUSP_addr, 0x02000000u)]
    [InlineData(HollyChip.SB_DDSUSP_addr, 0x02000000u)]
    [InlineData(HollyChip.SB_ADSUSP_addr, 0xa0000000u)]
    [InlineData(HollyChip.SB_E1SUSP_addr, 0xa0000000u)]
    [InlineData(HollyChip.SB_E2SUSP_addr, 0xa0000000u)]
    [InlineData(HollyChip.SB_DDSUSP_addr, 0xa0000000u)]
    public void SuspendCallbacksUseTheSameRegisterThroughBusAliases(uint suspend, uint alias)
    {
        using var machine = Create(Length);
        const uint triggerDistance = 12;
        const uint allowSuspend = 4;
        const uint requestedAndSuspended = 0x11;
        const uint readableSuspended = 0x10;
        machine.Chip.Write(suspend - triggerDistance, allowSuspend);
        machine.Chip.Write(suspend | alias, 1);
        Assert.Equal(requestedAndSuspended, machine.Chip.Register32(suspend));
        Assert.Equal(readableSuspended, machine.Chip.Read(suspend));
        Assert.Equal(readableSuspended, machine.Chip.Read(suspend | alias));
        machine.Chip.Write(suspend | alias, 0);
        Assert.Equal(machine.Chip.Read(suspend), machine.Chip.Read(suspend | alias));
        Assert.Equal(0u, machine.Chip.Read(suspend) & 1);
    }

    [Theory]
    [InlineData(HollyChip.SB_E1ST_addr)]
    [InlineData(HollyChip.SB_E2ST_addr)]
    [InlineData(HollyChip.SB_DDST_addr)]
    public void ActiveSuspendedExternalChannelIgnoresAnotherStart(uint start)
    {
        using var machine = Create(Length);
        uint offset = start - HollyChip.SB_ADST_addr;
        uint debug = HollyChip.SB_ADSTAGD_addr + offset / ParameterStride * DebugStride;
        machine.Chip.Write(HollyChip.SB_ADSTAR_addr + offset, Source);
        machine.Chip.Write(HollyChip.SB_ADSTAG_addr + offset, Destination);
        machine.Chip.Write(HollyChip.SB_ADLEN_addr + offset, Length);
        machine.Chip.Write(HollyChip.SB_ADEN_addr + offset, 1);
        machine.Chip.Write(HollyChip.SB_ADTSEL_addr + offset, 4);
        machine.Chip.Write(start + sizeof(uint), 1);
        machine.Chip.Write(start, 1);
        Assert.Equal(1u, machine.Chip.Read(start));
        // Sentinels make any second initialization of the debug counters observable.
        machine.Chip.Register32(debug) = Destination + BurstBytes;
        machine.Chip.Write(start, 1);
        Assert.Equal(Destination + BurstBytes, machine.Chip.Register32(debug));
        Assert.Equal(0u, machine.Host.Read32WithoutMmu(Destination));
        new Span<byte>(machine.Host.GetMemoryPointer(Source, Length), (int)Length).Fill(0xab);
        machine.Chip.Write(start + sizeof(uint), 0);
        Assert.Equal(0u, machine.Chip.Read(start));
        Assert.Equal(0xababababu, machine.Host.Read32WithoutMmu(Destination));
        new Span<byte>(machine.Host.GetMemoryPointer(Source, Length), (int)Length).Fill(0xcd);
        machine.Chip.Write(start + sizeof(uint), 0);
        Assert.Equal(0xababababu, machine.Host.Read32WithoutMmu(Destination));
    }

    [Theory]
    [InlineData(0u, 1u)]
    [InlineData(0x80000000u, 0u)]
    public void TransferPreservesProgrammingAndPublishesDebugCounters(uint control, uint enabledAfter)
    {
        using var machine = Create(Length | control);
        byte[] expected = Enumerable.Range(0, (int)Length).Select(x => (byte)x).ToArray();
        expected.CopyTo(new Span<byte>(machine.Host.GetMemoryPointer(Source, Length), (int)Length));
        machine.Chip.Write(HollyChip.SB_ADST_addr, 1);
        Assert.Equal(expected, new ReadOnlySpan<byte>(machine.Host.GetMemoryPointer(Destination, Length), (int)Length).ToArray());
        Assert.Equal(1u, machine.Chip.Read(HollyChip.SB_ADST_addr));
        Assert.Equal(0u, machine.Chip.SB_ISTNRM & Completion);
        int cycles = machine.Host.Requests[machine.Chip.G2EventId];
        Assert.Equal(1024, cycles);
        machine.Host.Events[machine.Chip.G2EventId](0, cycles, 0, 0);
        Assert.Equal(0u, machine.Chip.Read(HollyChip.SB_ADST_addr));
        Assert.Equal(Source, machine.Chip.SB_ADSTAR);
        Assert.Equal(Destination, machine.Chip.SB_ADSTAG);
        Assert.Equal(Length | control, machine.Chip.SB_ADLEN);
        Assert.Equal(Source + Length, machine.Chip.SB_ADSTARD);
        Assert.Equal(Destination + Length, machine.Chip.SB_ADSTAGD);
        Assert.Equal(Length, machine.Chip.SB_ADLEND);
        Assert.Equal(enabledAfter, machine.Chip.SB_ADEN);
        Assert.Equal(Completion, machine.Chip.SB_ISTNRM & Completion);
    }

    [Fact]
    public void ResetCancelsCompletionAndLateCallbackCannotRaiseInterrupt()
    {
        using var machine = Create(Length);
        machine.Chip.Write(HollyChip.SB_ADST_addr, 1);
        int id = machine.Chip.G2EventId;
        var callback = machine.Host.Events[id];
        machine.Chip.Reset(false);
        Assert.Equal(-1, machine.Host.Requests[id]);
        Assert.Equal(0, callback(0, 1024, 0, 0));
        Assert.Equal(0u, machine.Chip.SB_ISTNRM & Completion);
        Assert.Equal(0u, machine.Chip.SB_ADST);
        Assert.Equal(Source, machine.Chip.SB_ADSTAR);
        Assert.Equal(Length, machine.Chip.SB_ADLEN);
    }

    [Fact]
    public void DisablingAnActiveTransferCancelsItsEvent()
    {
        using var machine = Create(Length);
        machine.Chip.Write(HollyChip.SB_ADST_addr, 1);
        machine.Chip.Write(HollyChip.SB_ADEN_addr, 0);
        Assert.Equal(-1, machine.Host.Requests[machine.Chip.G2EventId]);
        machine.Host.Events[machine.Chip.G2EventId](0, 1024, 0, 0);
        Assert.Equal(0u, machine.Chip.SB_ISTNRM & Completion);
        Assert.Equal(0u, machine.Chip.SB_ADST);
    }

    [Fact]
    public void ProtectedMemoryIsRejectedBeforeCopy()
    {
        using var machine = Create(Length);
        machine.Chip.Write(HollyChip.SB_G2APRO_addr, 0x46597f00);
        machine.Chip.Write(HollyChip.SB_ADST_addr, 1);
        Assert.Equal(Overrun, machine.Chip.SB_ISTERR & Overrun);
        Assert.Equal(0u, machine.Chip.SB_ADST);
        Assert.Equal(0u, machine.Chip.SB_ADEN);
        Assert.Equal(0u, machine.Chip.SB_ISTNRM & Completion);
    }

    [Theory]
    [InlineData(64u)]
    [InlineData(0u)]
    public void CrossingTheRootAreaIsRejectedIncludingZeroLength32Mebibytes(uint length)
    {
        using var machine = Create(length);
        machine.Chip.Write(HollyChip.SB_ADSTAR_addr, 0x0fffffe0);
        machine.Chip.Write(HollyChip.SB_ADST_addr, 1);
        Assert.Equal(Overrun, machine.Chip.SB_ISTERR & Overrun);
        Assert.Equal(0u, machine.Chip.SB_ADST);
        Assert.Equal(0u, machine.Chip.SB_ISTNRM & Completion);
    }

    [Fact]
    public void SuspensionHoldsANotYetStartedBlockAndResumesItOnce()
    {
        using var machine = Create(Length);
        new Span<byte>(machine.Host.GetMemoryPointer(Source, Length), (int)Length).Fill(0xab);
        machine.Chip.Write(HollyChip.SB_ADTSEL_addr, 4);
        machine.Chip.Write(HollyChip.SB_ADSUSP_addr, 1);
        machine.Chip.Write(HollyChip.SB_ADST_addr, 1);
        Assert.Equal(0x10u, machine.Chip.Read(HollyChip.SB_ADSUSP_addr));
        Assert.Equal(0u, machine.Host.Read32WithoutMmu(Destination));
        Assert.Equal(-1, machine.Host.Requests[machine.Chip.G2EventId]);
        machine.Chip.Write(HollyChip.SB_ADSUSP_addr, 0);
        Assert.Equal(0xababababu, machine.Host.Read32WithoutMmu(Destination));
        Assert.Equal(1024, machine.Host.Requests[machine.Chip.G2EventId]);
        machine.Host.Events[machine.Chip.G2EventId](0, 1024, 0, 0);
        machine.Chip.Write(HollyChip.SB_ADSUSP_addr, 0);
        Assert.Equal(Completion, machine.Chip.SB_ISTNRM & Completion);
        Assert.Equal(Source, machine.Chip.SB_ADSTAR);
        Assert.Equal(0u, machine.Chip.SB_ADST);
    }

    private static HollyTestContext Create(uint length)
    {
        var machine = new HollyTestContext();
        bool ready = false;
        try
        {
            machine.Chip.Initialize();
            machine.Chip.Reset(true);
            machine.Chip.Write(HollyChip.SB_G2APRO_addr, ProtectionUnlocked);
            machine.Chip.Write(HollyChip.SB_ADSTAR_addr, Source);
            machine.Chip.Write(HollyChip.SB_ADSTAG_addr, Destination);
            machine.Chip.Write(HollyChip.SB_ADLEN_addr, length);
            machine.Chip.Write(HollyChip.SB_ADEN_addr, 1);
            ready = true;
            return machine;
        }
        finally { if (!ready) machine.Dispose(); }
    }
}
