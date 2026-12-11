using System.Buffers.Binary;
using RetroMediaLab.Chips.Controllers.Sega.Holly;
using HollyChip = RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;

namespace RetroMediaLab.Chips.Tests.Controllers.Sega.Holly;

public sealed unsafe class HollyMapleDmaTests
{
    private const uint Address = 0x0c000000;
    private const uint Nop = 7u << 8;
    private const uint Last = 1u << 31;
    private const uint InvalidAddress = 1u << ((int)HollyInterruptId.MapleInvalidAddress & 0xff);
    private const uint Completed = 1u << (int)HollyInterruptId.MapleDma;

    [Fact]
    public void ProtectionAppliesToTheReplyAndNotTheCommandTable()
    {
        using var machine = Create(Address);
        const uint reply = 0x0d002000;
        machine.Chip.Write(HollyChip.SB_MDAPRO_addr, 0x61555050);
        BinaryPrimitives.WriteUInt32LittleEndian(new Span<byte>(machine.Host.Ram, 4), Last);
        BinaryPrimitives.WriteUInt32LittleEndian(new Span<byte>(machine.Host.Ram + 4, 4), reply);
        BinaryPrimitives.WriteUInt32LittleEndian(new Span<byte>(machine.Host.Ram + 8, 4), 0x01000000);
        machine.Chip.Write(HollyChip.SB_MDST_addr, 1);
        Assert.Single(machine.Chip.MapleDma.DmaOut);
        machine.Host.Events[machine.Chip.MapleEventId](0, 0, 0, 0);
        Assert.Equal(uint.MaxValue, machine.Host.Read32WithoutMmu(reply));
        Assert.Equal(0u, machine.Chip.SB_ISTERR);
        Assert.Equal(Completed, machine.Chip.SB_ISTNRM & Completed);
        Assert.Equal(0u, machine.Chip.SB_MDST);
    }

    [Fact]
    public void LastNopReadsOnlyItsSingleControlWord()
    {
        using var machine = Create(Address);
        BinaryPrimitives.WriteUInt32LittleEndian(new Span<byte>(machine.Host.Ram, sizeof(uint)), Last | Nop);
        machine.Chip.Write(HollyChip.SB_MDST_addr, 1);
        Assert.Equal(1, machine.Host.ReadCount);
        Assert.Equal(Address, machine.Host.LastRead);
        Assert.Equal(0u, machine.Chip.SB_ISTERR & InvalidAddress);
        machine.Host.Events[machine.Chip.MapleEventId](0, 0, 0, 0);
        Assert.Equal(Completed, machine.Chip.SB_ISTNRM & Completed);
    }

    [Fact]
    public void MissingEndCannotScanRamMirrorsForever()
    {
        using var machine = Create(Address);
        for (int offset = 0; offset < machine.Host.RamSize; offset += sizeof(uint))
            BinaryPrimitives.WriteUInt32LittleEndian(new Span<byte>(machine.Host.Ram + offset, sizeof(uint)), Nop);
        machine.Chip.Write(HollyChip.SB_MDST_addr, 1);
        Assert.Equal((int)machine.Host.RamSize / sizeof(uint), machine.Host.ReadCount);
        Assert.Equal(InvalidAddress, machine.Chip.SB_ISTERR & InvalidAddress);
        Assert.Equal(0u, machine.Chip.SB_MDST);
        Assert.Equal(-1, machine.Host.Requests[machine.Chip.MapleEventId]);
        Assert.Empty(machine.Chip.MapleDma.DmaOut);
    }

    [Theory]
    [InlineData(0x04000000u)]
    [InlineData(0x10000000u)]
    public void NonRamDescriptorIsNotRead(uint address)
    {
        using var machine = Create(address);
        machine.Chip.Write(HollyChip.SB_MDST_addr, 1);
        Assert.Equal(0, machine.Host.ReadCount);
        Assert.Equal(InvalidAddress, machine.Chip.SB_ISTERR & InvalidAddress);
        Assert.Equal(0u, machine.Chip.SB_MDST);
    }

    [Fact]
    public void TruncatedStartDoesNotReadSecondHeaderOrPayload()
    {
        using var machine = Create(Address);
        machine.Chip.SB_MDSTAR = 0x0ffffffc;
        machine.Chip.Write(HollyChip.SB_MDST_addr, 1);
        Assert.Equal(1, machine.Host.ReadCount);
        Assert.Equal(0x0ffffffcu, machine.Host.LastRead);
        Assert.Equal(InvalidAddress, machine.Chip.SB_ISTERR & InvalidAddress);
        Assert.Equal(0u, machine.Chip.SB_MDST);
    }

    [Fact]
    public void ResetClearsOccupancyAndCancelsPendingEvent()
    {
        using var machine = Create(Address);
        machine.Chip.MapleDma.SdckbOccupied = true;
        machine.Chip.MapleDma.DdtPendingReset = true;
        machine.Host.Request(machine.Chip.MapleEventId, 100);
        machine.Chip.Reset(false);
        Assert.False(machine.Chip.MapleDma.SdckbOccupied);
        Assert.False(machine.Chip.MapleDma.DdtPendingReset);
        Assert.Equal(-1, machine.Host.Requests[machine.Chip.MapleEventId]);
        machine.Host.Events[machine.Chip.MapleEventId](0, 100, 0, 0);
        Assert.Equal(0u, machine.Chip.SB_ISTNRM & Completed);
    }

    [Fact]
    public void ProtectedReplyStopsWithoutNormalCompletionOrMemoryWrite()
    {
        using var machine = Create(Address);
        machine.Chip.MapleDma.ReserveDmaReply(Address, 1)[0] = 0xabcdef01;
        machine.Chip.SB_MDST = 1;
        machine.Chip.Write(HollyChip.SB_MDAPRO_addr, 0x61557f7f);
        machine.Host.Events[machine.Chip.MapleEventId](0, 0, 0, 0);
        Assert.Equal(0u, machine.Host.Read32WithoutMmu(Address));
        Assert.Equal(1u << ((int)HollyInterruptId.MapleOverrun & 0xff), machine.Chip.SB_ISTERR);
        Assert.Equal(0u, machine.Chip.SB_ISTNRM & Completed);
        Assert.Equal(0u, machine.Chip.SB_MDST);
        Assert.Empty(machine.Chip.MapleDma.DmaOut);
    }

    [Fact]
    public void DisabledDmaCannotPublishQueuedRepliesFromALateCallback()
    {
        using var machine = Create(Address);
        machine.Chip.MapleDma.ReserveDmaReply(Address, 1)[0] = 0xabcdef01;
        machine.Chip.SB_MDST = 1;
        machine.Host.Request(machine.Chip.MapleEventId, 100);
        machine.Chip.Write(HollyChip.SB_MDEN_addr, 0);
        machine.Host.Events[machine.Chip.MapleEventId](0, 100, 0, 0);
        Assert.Equal(0u, machine.Host.Read32WithoutMmu(Address));
        Assert.Equal(-1, machine.Host.Requests[machine.Chip.MapleEventId]);
        Assert.Equal(0u, machine.Chip.SB_ISTNRM & Completed);
        Assert.Empty(machine.Chip.MapleDma.DmaOut);
    }

    private static HollyTestContext Create(uint address)
    {
        var machine = new HollyTestContext();
        bool ready = false;
        try
        {
            machine.Chip.Initialize();
            machine.Chip.Reset(true);
            machine.Chip.Write(HollyChip.SB_MDSTAR_addr, address);
            machine.Chip.Write(HollyChip.SB_MDEN_addr, 1);
            ready = true;
            return machine;
        }
        finally { if (!ready) machine.Dispose(); }
    }
}
