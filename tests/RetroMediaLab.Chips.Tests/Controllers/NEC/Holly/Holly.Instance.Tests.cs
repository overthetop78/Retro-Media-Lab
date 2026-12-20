using System.IO;
using RetroMediaLab.Chips.Controllers.NEC.Holly;
using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;

namespace RetroMediaLab.Chips.Tests.Controllers.NEC.Holly;

public sealed class HollyInstanceTests
{
    [Fact]
    public void RegistersInterruptsAndEventsBelongToTheirInstance()
    {
        using var first = new HollyTestContext();
        using var second = new HollyTestContext();
        first.Chip.Initialize();
        second.Chip.Initialize();
        first.Chip.Reset(true);
        second.Chip.Reset(true);
        first.Chip.Write(HollyChip.SB_LMMODE0_addr, 1);
        first.Chip.Write(HollyChip.SB_LMMODE1_addr, 1);
        Assert.Equal(1u, first.Chip.Read(HollyChip.SB_LMMODE0_addr));
        Assert.Equal(1u, first.Chip.Read(HollyChip.SB_LMMODE1_addr));
        Assert.Equal(0u, second.Chip.Read(HollyChip.SB_LMMODE0_addr));
        Assert.Equal(0u, second.Chip.Read(HollyChip.SB_LMMODE1_addr));
        first.Chip.Write(HollyChip.SB_IML2NRM_addr, 1u << (int)HollyInterruptId.YuvDma);
        first.Chip.Interrupts.RaiseInterrupt(HollyInterruptId.YuvDma);
        Assert.NotEqual(0u, first.Chip.Read(HollyChip.SB_ISTNRM_addr));
        Assert.Equal(0u, second.Chip.Read(HollyChip.SB_ISTNRM_addr));
        Assert.Equal(0u, second.Chip.Read(HollyChip.SB_IML2NRM_addr));
        Assert.True(first.Host.Interrupts[HollyInterruptLevel.Level2]);
        Assert.False(second.Host.Interrupts[HollyInterruptLevel.Level2]);
        Assert.NotEmpty(first.Host.Events);
        Assert.NotEmpty(second.Host.Events);
        first.Chip.Dispose();
        Assert.Empty(first.Host.Events);
        Assert.Null(first.Host.ExternalInterrupt);
        Assert.Null(first.Host.Channel2Service);
        Assert.NotEmpty(second.Host.Events);
        Assert.NotNull(second.Host.ExternalInterrupt);
        Assert.NotNull(second.Host.Channel2Service);
        second.Chip.Write(HollyChip.SB_LMMODE1_addr, 1);
        Assert.Equal(1u, second.Chip.Read(HollyChip.SB_LMMODE1_addr));
    }

    [Fact]
    public void ContextRestorationDoesNotShareRegisterStorage()
    {
        using var first = new HollyTestContext();
        using var second = new HollyTestContext();
        first.Chip.Initialize();
        second.Chip.Initialize();
        first.Chip.Reset(true);
        second.Chip.Reset(true);
        first.Chip.Write(HollyChip.SB_GDSTAR_addr, 0x0C001020);
        first.Chip.SB_ISTNRM1 = 0x1234;
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true))
            first.Chip.Serialize(writer);
        stream.Position = 0;
        using (var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, leaveOpen: true))
            second.Chip.Deserialize(reader, 842);
        Assert.Equal(stream.Length, stream.Position);
        Assert.Equal(first.Chip.Read(HollyChip.SB_GDSTAR_addr), second.Chip.Read(HollyChip.SB_GDSTAR_addr));
        Assert.Equal(first.Chip.SB_ISTNRM1, second.Chip.SB_ISTNRM1);
        second.Chip.Write(HollyChip.SB_GDSTAR_addr, 0x0C002040);
        Assert.Equal(0x0C001020u, first.Chip.Read(HollyChip.SB_GDSTAR_addr));
    }

    [Fact]
    public void FailedInitializationDetachesEveryOwnedEventAndBorrowedConnection()
    {
        using var fixture = new HollyTestContext();
        fixture.Host.FailInitialization = true;
        Assert.Throws<InvalidOperationException>(() => fixture.Chip.Initialize());
        Assert.Empty(fixture.Host.Events);
        Assert.Null(fixture.Host.ExternalInterrupt);
        Assert.Null(fixture.Host.SoundInterrupt);
        Assert.Null(fixture.Host.Channel2Service);
        fixture.Chip.Dispose();
        Assert.Throws<ObjectDisposedException>(() => fixture.Chip.Initialize());
    }
}
