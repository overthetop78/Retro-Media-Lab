using System.Buffers.Binary;
using RetroMediaLab.Chips.Controllers.Sega.Holly;
using HollyChip = RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;

namespace RetroMediaLab.Chips.Tests.Controllers.Sega.Holly;

public sealed unsafe class HollySortDmaTests
{
    [Fact]
    public void CompletePacketReachesTheGraphicsDeviceBeforeCompletion()
    {
        using var machine = new HollyTestContext();
        machine.Chip.Initialize();
        machine.Chip.Reset(true);
        const uint table = 0x0c004000, packet = 0x0c005000;
        const int length = 2048;
        Span<byte> data = new(machine.Host.GetMemoryPointer(packet, length), length);
        for (int i = 0; i < data.Length; i++) data[i] = (byte)(i * 37 + 11);
        BinaryPrimitives.WriteUInt32LittleEndian(data[HollyBusConstants.SortDataSizeOffset..], length / 32);
        BinaryPrimitives.WriteUInt32LittleEndian(data[HollyBusConstants.SortNextLinkOffset..], 2);
        BinaryPrimitives.WriteUInt32LittleEndian(new Span<byte>(machine.Host.GetMemoryPointer(table, 4), 4), 0x5000);
        machine.Chip.Write(HollyChip.SB_SDSTAW_addr, table);
        machine.Chip.Write(HollyChip.SB_SDBAAW_addr, 0x0c000000);
        machine.Chip.Write(HollyChip.SB_SDWLT_addr, 1);
        machine.Chip.Write(HollyChip.SB_SDST_addr, 1);

        Assert.Equal(data.ToArray(), machine.Graphics.SortData.ToArray());
        Assert.Equal(0u, machine.Chip.SB_SDST);
        Assert.Equal(table + 32, machine.Chip.SB_SDSTAW);
        Assert.NotEqual(0u, machine.Chip.SB_ISTNRM & (1u << (int)HollyInterruptId.PvrSortDma));
    }
}
