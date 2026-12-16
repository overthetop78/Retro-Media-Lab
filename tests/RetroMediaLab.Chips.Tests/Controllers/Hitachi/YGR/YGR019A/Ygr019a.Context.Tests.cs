using System.IO;
using System.Buffers.Binary;
using RetroMediaLab.Chips.Common.Diagnostics;
using RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;

namespace RetroMediaLab.Chips.Tests.Controllers.Hitachi.YGR.YGR019A;

public sealed class Ygr019aContextTests
{
    private const int ContextLength = 8250;
    private const int Capacity = 4096;

    private static Ygr019a Create() => new(() => { }, () => { }, _ => { });

    private static byte[] Capture(Ygr019a chip)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        chip.CaptureContext(writer);
        return stream.ToArray();
    }

    private static void Restore(Ygr019a chip, byte[] bytes)
    {
        using var stream = new MemoryStream(bytes, writable: false);
        using var reader = new BinaryReader(stream);
        chip.RestoreContext(reader);
        Assert.Equal(stream.Length, stream.Position);
    }

    [Fact]
    public void ContextHasFixedSizeAndLittleEndianVersion()
    {
        byte[] bytes = Capture(Create());
        Assert.Equal(ContextLength, bytes.Length);
        Assert.Equal(new byte[] { 1, 0, 0, 0 }, bytes[..4]);
    }

    [Fact]
    public void EveryRegisterRestoresFromIndependentBinaryLayoutWithoutCallbacks()
    {
        ushort[] registers = [9, 3, 0x70, 2, 0x60, 0x1234, 0xFFFF,
            0x1122, 0x2233, 0x3344, 0x4455, 0x5566, 0x6677, 0x7788,
            0x8899, 0x99AA, 3, 0xAABB, 0x3F, 0xD7, 0xFF];
        byte[] bytes = new byte[ContextLength];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, 1);
        for (int i = 0; i < registers.Length; i++)
            BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(4 + 2 * i), registers[i]);
        // Independent pointers are legal after empty reads.
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(46), 17);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(50), 29);
        int callbacks = 0;
        var chip = new Ygr019a(() => callbacks++, () => callbacks++, _ => callbacks++);
        Restore(chip, bytes);
        Assert.Equal(0, callbacks);
        Assert.Equal(bytes, Capture(chip));
        Assert.Equal(0xFFFF, chip.HostReadWord(0x0C));
        Assert.Equal(0x1234, chip.HostReadWord(8));
        Assert.Equal(0x99AA, chip.HostReadWord(0x28));
        Assert.Equal(3, chip.Register0C);
        uint[] offsets = [2, 4, 6, 8, 10];
        for (int i = 0; i < offsets.Length; i++)
            Assert.Equal(registers[i], chip.LocalReadWord(offsets[i]));
        for (int i = 0; i < 4; i++)
            Assert.Equal(registers[7 + i], chip.LocalReadWord((uint)(0x10 + 2 * i)));
        for (int i = 0; i < 4; i++)
            Assert.Equal(registers[11 + i], chip.HostReadWord((uint)(0x18 + 4 * i)));
        Assert.Equal(0xAABB, chip.LocalReadWord(0x0E));
        Assert.Equal(0x3F, chip.LocalReadWord(0x18));
        Assert.Equal(0xD7, chip.LocalReadWord(0x1A));
        Assert.Equal(0xFF, chip.LocalReadWord(0x1C));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(15)]
    public void TransferControlBitsSurviveRestoration(int control)
    {
        var source = Create();
        source.LocalWriteWord(2, (ushort)control);
        var target = Create();
        Restore(target, Capture(source));
        Assert.Equal(control, target.LocalReadWord(2));
        Assert.Equal(source.DreqAsserted(), target.DreqAsserted());
    }

    [Theory]
    [InlineData(7)]
    [InlineData(Capacity)]
    public void PartialAndFullFifoPreserveDataSaturationAndDreq(int count)
    {
        var source = Create();
        source.LocalWriteWord(2, 5);
        for (int i = 0; i < count; i++) source.HostWriteWord(0, (ushort)(i + 1));
        var target = Create();
        byte[] bytes = Capture(source);
        Restore(target, bytes);
        Assert.Equal(bytes, Capture(target));
        Assert.True(target.DreqAsserted());
        if (count == Capacity) target.HostWriteWord(0, 0xFFFF);
        for (int i = 0; i < count; i++) Assert.Equal(i + 1, target.LocalReadWord(0));
        Assert.False(target.DreqAsserted());
        Assert.Equal(5, target.LocalReadWord(2));
    }

    [Fact]
    public void WrappedFifoPreservesOrder()
    {
        var source = Create();
        source.LocalWriteWord(2, 1);
        for (int i = 0; i < Capacity; i++) source.HostWriteWord(0, (ushort)i);
        for (int i = 0; i < Capacity - 3; i++) source.LocalReadWord(0);
        for (int i = 0; i < 10; i++) source.HostWriteWord(0, (ushort)(5000 + i));
        var target = Create();
        Restore(target, Capture(source));
        for (int i = Capacity - 3; i < Capacity; i++) Assert.Equal(i, target.LocalReadWord(0));
        for (int i = 0; i < 10; i++) Assert.Equal(5000 + i, target.LocalReadWord(0));
    }

    [Fact]
    public void EmptyFifoPreservesResidualWordsAndIndependentReadPointer()
    {
        var source = Create();
        source.LocalWriteWord(2, 1);
        source.HostWriteWord(0, 0x1234);
        source.HostWriteWord(0, 0xABCD);
        source.LocalWriteWord(2, 2);
        source.LocalWriteWord(2, 0);
        Assert.Equal(0x1234, source.LocalReadWord(0));
        var target = Create();
        Restore(target, Capture(source));
        Assert.Equal(0xABCD, target.LocalReadWord(0));
        Assert.False(target.DreqAsserted());
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(46, -1)]
    [InlineData(46, Capacity)]
    [InlineData(50, -1)]
    [InlineData(50, Capacity)]
    [InlineData(54, -1)]
    [InlineData(54, Capacity + 1)]
    public void InvalidVersionOrCountersLeaveTargetUnchanged(int offset, int value)
    {
        byte[] invalid = Capture(Create());
        BinaryPrimitives.WriteInt32LittleEndian(invalid.AsSpan(offset), value);
        var target = Create();
        target.LocalWriteWord(0, 0xCAFE);
        byte[] before = Capture(target);
        Assert.Throws<ChipException>(() => Restore(target, invalid));
        Assert.Equal(before, Capture(target));
    }

    [Theory]
    [InlineData(4, 0x10)]
    [InlineData(6, 4)]
    [InlineData(8, 0x80)]
    [InlineData(10, 4)]
    [InlineData(12, 0x80)]
    [InlineData(14, 0x4000)]
    [InlineData(36, 4)]
    [InlineData(40, 0x40)]
    [InlineData(42, 0x20)]
    [InlineData(44, 0x100)]
    public void InvalidRegisterBitsLeaveTargetUnchanged(int offset, int value)
    {
        byte[] invalid = Capture(Create());
        BinaryPrimitives.WriteUInt16LittleEndian(invalid.AsSpan(offset), (ushort)value);
        var target = Create();
        target.LocalWriteWord(0, 0xCAFE);
        byte[] before = Capture(target);
        Assert.Throws<ChipException>(() => Restore(target, invalid));
        Assert.Equal(before, Capture(target));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(45)]
    [InlineData(57)]
    [InlineData(58)]
    [InlineData(ContextLength - 1)]
    public void TruncatedContextLeavesTargetAndInterruptsUnchanged(int length)
    {
        byte[] truncated = Capture(Create())[..length];
        int callbacks = 0;
        var target = new Ygr019a(() => callbacks++, () => callbacks++, _ => callbacks++);
        target.LocalWriteWord(0, 0xCAFE);
        byte[] before = Capture(target);
        Assert.Throws<EndOfStreamException>(() => Restore(target, truncated));
        Assert.Equal(before, Capture(target));
        Assert.Equal(0, callbacks);
    }
}
