using System.IO;
using RetroMediaLab.Chips.Controllers.Sega.Holly;
using HollyChip = RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;

namespace RetroMediaLab.Chips.Tests.Controllers.Sega.Holly;

public sealed unsafe class HollyDmaStateTests
{
    [Fact]
    public void LegacyMapleContextClearsPreviousOccupancy()
    {
        using var machine = new HollyTestContext();
        machine.Chip.MapleDma.SdckbOccupied = true;
        using var state = new MemoryStream();
        using (var writer = new BinaryWriter(state, System.Text.Encoding.UTF8, true))
        {
            writer.Write(false);
            writer.Write(0u);
        }
        state.Position = 0;
        using var reader = new BinaryReader(state);
        machine.Chip.MapleDma.Deserialize(reader, HollyBusConstants.MapleOccupancyContextVersion - 1);
        Assert.False(machine.Chip.MapleDma.SdckbOccupied);
        Assert.Equal(state.Length, state.Position);
    }

    [Fact]
    public void SuspendedG2BlockRestoresWithoutPrematureOrDuplicateCopy()
    {
        using var machine = new HollyTestContext();
        machine.Chip.Initialize();
        machine.Chip.Reset(true);
        const uint source = 0x0c001000, destination = 0x00802000, length = 256;
        new Span<byte>(machine.Host.GetMemoryPointer(source, length), (int)length).Fill(0xab);
        machine.Chip.Write(HollyChip.SB_G2APRO_addr, 0x4659007f);
        machine.Chip.Write(HollyChip.SB_ADSTAR_addr, source);
        machine.Chip.Write(HollyChip.SB_ADSTAG_addr, destination);
        machine.Chip.Write(HollyChip.SB_ADLEN_addr, length);
        machine.Chip.Write(HollyChip.SB_ADEN_addr, 1);
        machine.Chip.Write(HollyChip.SB_ADTSEL_addr, 4);
        machine.Chip.Write(HollyChip.SB_ADSUSP_addr, 1);
        machine.Chip.Write(HollyChip.SB_ADST_addr, 1);
        using var state = new MemoryStream();
        using (var writer = new BinaryWriter(state, System.Text.Encoding.UTF8, true)) machine.Chip.Serialize(writer);
        machine.Chip.Reset(false);
        state.Position = 0;
        using var reader = new BinaryReader(state);
        machine.Chip.Deserialize(reader, HollyBusConstants.MapleOccupancyContextVersion);
        Assert.Equal(0u, machine.Host.Read32WithoutMmu(destination));
        Assert.Equal(1u, machine.Chip.Read(HollyChip.SB_ADST_addr));
        machine.Chip.Write(HollyChip.SB_ADSUSP_addr, 0);
        Assert.Equal(0xababababu, machine.Host.Read32WithoutMmu(destination));
        new Span<byte>(machine.Host.GetMemoryPointer(source, length), (int)length).Fill(0xcd);
        machine.Chip.Write(HollyChip.SB_ADSUSP_addr, 0);
        Assert.Equal(0xababababu, machine.Host.Read32WithoutMmu(destination));
        int cycles = machine.Host.Requests[machine.Chip.G2EventId];
        machine.Host.Events[machine.Chip.G2EventId](0, cycles, 0, 0);
        Assert.Equal(0u, machine.Chip.Read(HollyChip.SB_ADST_addr));
        Assert.NotEqual(0u, machine.Chip.SB_ISTNRM & (1u << (int)HollyInterruptId.SpuDma));
    }
}
