using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Interfaces;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Services;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Constants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Services;
namespace RetroMediaLab.Chips.Tests.Controllers.Adaptec.AIC300;

public sealed class Aic300BufferCycleTests
{
    [Fact]
    public void RamRequestsPublishTheirChangedLevelsAndCancellationIdentities()
    {
        var ram = new byte[1024];
        var buffer = CreateBuffer(ram);
        buffer.TryWrite(0x53, 0xc4);
        buffer.ConfigureClockedTransfers(true);
        var peripheral = new List<(bool Pending, uint Epoch)>();
        var host = new List<(bool Pending, uint Epoch)>();
        buffer.PeripheralCycleChanged += (pending, epoch) =>
        {
            Assert.Equal(buffer.PeripheralCyclePending, pending);
            Assert.Equal(buffer.PeripheralCycleEpoch, epoch);
            peripheral.Add((pending, epoch));
        };
        buffer.HostCycleChanged += (pending, epoch) =>
        {
            Assert.Equal(buffer.HostCyclePending, pending);
            Assert.Equal(buffer.HostCycleEpoch, epoch);
            host.Add((pending, epoch));
        };
        var a = buffer.PeripheralCycleEpoch;
        buffer.RequestBufferWrite(0xa5);
        buffer.RequestBufferWrite(0x3c);
        Assert.Single(peripheral);
        Assert.Equal(0, buffer.WritePointer);
        Assert.True(buffer.CompletePeripheralCycle());
        Assert.True(buffer.TryCompleteBufferWrite());
        Assert.Equal(0x3c, ram[0]);
        buffer.CancelBufferTransfers();
        buffer.CancelBufferTransfers();
        Assert.Equal(new[] { (true, a), (false, a), (false, a + 1), (false, a + 2) }, peripheral);

        var b = buffer.HostCycleEpoch;
        Assert.True(buffer.RequestHostWrite(0x5a));
        Assert.False(buffer.RequestHostWrite(0x6b));
        Assert.Single(host);
        Assert.True(buffer.CompleteHostCycle());
        Assert.True(buffer.TryTakeHostCycle(out _));
        Assert.Equal(0x5a, ram[1]);
        buffer.CancelHostTransfer();
        Assert.False(buffer.RequestHostWrite(0x6b));
        Assert.Equal(new[] { (true, b), (false, b), (false, b + 1) }, host);
    }

    [Fact]
    public void RequestsDoNotTouchRamOrPointersUntilThePeripheralCycleIsGranted()
    {
        var ram = new byte[1024];
        var buffer = CreateBuffer(ram);
        buffer.RequestBufferWrite(0xa5);
        Assert.Equal(0, ram[0]);
        Assert.Equal(0, buffer.WritePointer);
        Assert.False(buffer.TryCompleteBufferWrite());
        Assert.True(buffer.CompletePeripheralCycle());
        Assert.Equal(0xa5, ram[0]);
        Assert.Equal(1, buffer.WritePointer);
        Assert.True(buffer.TryCompleteBufferWrite());
        Assert.False(buffer.TryCompleteBufferWrite());
        buffer.RequestBufferRead();
        Assert.Equal(0, buffer.ReadPointer);
        Assert.False(buffer.TryCompleteBufferRead(out _));
        Assert.True(buffer.CompletePeripheralCycle());
        Assert.Equal(1, buffer.ReadPointer);
        Assert.True(buffer.TryCompleteBufferRead(out var value));
        Assert.Equal(0xa5, value);
        Assert.False(buffer.TryCompleteBufferRead(out _));
    }

    [Fact]
    public void UnservicedInputIsALatchRatherThanAnInventedSectorQueue()
    {
        var ram = new byte[1024];
        var buffer = CreateBuffer(ram);
        buffer.RequestBufferWrite(0x11);
        buffer.RequestBufferWrite(0x22);
        Assert.True(buffer.CompletePeripheralCycle());
        Assert.Equal(0x22, ram[0]);
        Assert.Equal(1, buffer.WritePointer);
        Assert.False(buffer.CompletePeripheralCycle());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CancelAndResetDiscardPendingCyclesWithoutChangingRam(bool reset)
    {
        var ram = Enumerable.Repeat((byte)0x5a, 1024).ToArray();
        var buffer = CreateBuffer(ram);
        buffer.RequestBufferWrite(0xa5);
        if (reset) buffer.TryWrite(0x59, 1);
        else buffer.CancelBufferTransfers();
        Assert.False(buffer.PeripheralCyclePending);
        Assert.False(buffer.CompletePeripheralCycle());
        Assert.All(ram, value => Assert.Equal(0x5a, value));
        Assert.Equal(0, buffer.WritePointer);
    }

    private static Aic300 CreateBuffer(byte[] ram)
    {
        var result = new Aic300(ram);
        result.TryWrite(0x59, 0);
        result.TryWrite(0x54, 3);
        result.ConfigureClockedTransfers(true);
        return result;
    }
}
