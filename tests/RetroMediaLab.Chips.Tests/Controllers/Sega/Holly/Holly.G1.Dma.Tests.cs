using System.Buffers.Binary;
using RetroMediaLab.Chips.Controllers.Sega.Holly;
using HollyChip = RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;

namespace RetroMediaLab.Chips.Tests.Controllers.Sega.Holly;

public sealed unsafe class HollyG1DmaTests
{
    private const uint Destination = 0x0c001000;
    private const uint DmaOperationAddress = 0xffa00040;
    private const uint DmaOperation = 0x8201;
    private const uint MaximumLength = 0x02000000;
    private const uint DmaInterrupt = 1u << (int)HollyInterruptId.GdromDma;

    [Fact]
    public void EmptySourceReturnsWithoutAdvancingOrCompleting()
    {
        var source = new Source([]) { Pending = true };
        using var machine = Create(source, 32);
        Assert.True(Service(machine) > 0);
        Assert.Equal(1, source.Reads);
        Assert.Equal(0u, machine.Chip.SB_GDLEND);
        Assert.Equal(Destination, machine.Chip.SB_GDSTARD);
        Assert.Equal(0u, machine.Chip.SB_ISTNRM & DmaInterrupt);
        Assert.Equal(0, source.Completions);
    }

    [Fact]
    public void PartialSourceCountsOnlyCopiedBytesAndCanResume()
    {
        byte[] data = Enumerable.Range(0, 64).Select(i => (byte)i).ToArray();
        var source = new Source(data) { Pending = true, ResponseSize = 32, EmptyAfterReads = 1 };
        using var machine = Create(source, 64);
        Service(machine);
        Assert.Equal(2, source.Reads);
        Assert.Equal(32u, machine.Chip.SB_GDLEND);
        Assert.Equal(Destination + 32, machine.Chip.SB_GDSTARD);
        Assert.Equal(data[..32], new ReadOnlySpan<byte>(machine.Host.GetMemoryPointer(Destination, 32), 32).ToArray());
        Assert.Equal(1u, machine.Chip.SB_GDST);
        Assert.Equal(0u, machine.Chip.SB_ISTNRM & DmaInterrupt);
        source.EmptyAfterReads = int.MaxValue;
        source.Pending = false;
        Service(machine);
        Assert.Equal(64u, machine.Chip.SB_GDLEND);
        Assert.Equal(Destination + 64, machine.Chip.SB_GDSTARD);
        Assert.Equal(data, new ReadOnlySpan<byte>(machine.Host.GetMemoryPointer(Destination, 64), 64).ToArray());
        Assert.Equal(0u, machine.Chip.SB_GDST);
        Assert.Equal(DmaInterrupt, machine.Chip.SB_ISTNRM & DmaInterrupt);
        Assert.Equal(1, source.Completions);
        Service(machine);
        Assert.Equal(1, source.Completions);
    }

    [Fact]
    public void ZeroLengthFinishesAt32MebibytesWithoutRelyingOnCounterWrap()
    {
        var source = new Source(new byte[32]);
        using var machine = Create(source, 0);
        machine.Chip.SB_GDLEND = MaximumLength - 32;
        Assert.Equal(0, Service(machine));
        Assert.Equal(0u, machine.Chip.SB_GDLEND);
        Assert.Equal(0u, machine.Chip.SB_GDST);
        Assert.Equal(DmaInterrupt, machine.Chip.SB_ISTNRM & DmaInterrupt);
        Assert.Equal(1, source.Completions);
    }

    [Fact]
    public void RestoredCounterBeyondLengthDoesNotUnderflow()
    {
        var source = new Source(new byte[64]);
        using var machine = Create(source, 32);
        machine.Chip.SB_GDLEND = 64;
        Assert.Equal(0, Service(machine));
        Assert.Equal(0, source.Reads);
        Assert.Equal(64u, machine.Chip.SB_GDLEND);
        Assert.Equal(Destination, machine.Chip.SB_GDSTARD);
        Assert.Equal(0u, machine.Chip.SB_ISTNRM & DmaInterrupt);
    }

    [Fact]
    public void UnsupportedDirectionDoesNotReportAFictitiousTransfer()
    {
        var source = new Source(new byte[32]);
        using var machine = Create(source, 32, direction: 0);
        Assert.Equal(0, Service(machine));
        Assert.Equal(0, source.Reads);
        Assert.Equal(0u, machine.Chip.SB_GDLEND);
        Assert.Equal(Destination, machine.Chip.SB_GDSTARD);
        Assert.Equal(0u, machine.Chip.SB_ISTNRM & DmaInterrupt);
        Assert.Equal(0, source.Completions);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(31)]
    public void ByteLengthCompletesTheFinalBurstWithZeroPadding(int length)
    {
        byte[] data = Enumerable.Repeat((byte)0xab, length).ToArray();
        var source = new Source(data);
        using var machine = Create(source, (uint)length);
        Assert.Equal(0, Service(machine));
        Assert.Equal(1, source.Reads);
        Assert.Equal(32u, machine.Chip.SB_GDLEND);
        Assert.Equal(Destination + 32, machine.Chip.SB_GDSTARD);
        byte[] expected = new byte[32]; data.CopyTo(expected, 0);
        Assert.Equal(expected, new ReadOnlySpan<byte>(machine.Host.GetMemoryPointer(Destination, 32), 32).ToArray());
        Assert.Equal(DmaInterrupt, machine.Chip.SB_ISTNRM & DmaInterrupt);
        Assert.Equal(1, source.Completions);
    }

    [Fact]
    public void OversizedDeviceResponseIsNotCopiedOrCounted()
    {
        var source = new Source(new byte[64]) { IgnoreMaximum = true };
        using var machine = Create(source, 32);
        Assert.Equal(0, Service(machine));
        Assert.Equal(1, source.Reads);
        Assert.Equal(0u, machine.Chip.SB_GDLEND);
        Assert.Equal(Destination, machine.Chip.SB_GDSTARD);
        Assert.Equal(0u, machine.Chip.SB_ISTNRM & DmaInterrupt);
        Assert.Equal(0, source.Completions);
    }

    private static HollyTestContext Create(Source source, uint length, uint direction = 1)
    {
        var machine = new HollyTestContext();
        bool ready = false;
        try
        {
            machine.Chip.AttachG1Device(source);
            machine.Chip.Initialize();
            machine.Chip.Reset(true);
            machine.Chip.G1.FastLoad = true;
            BinaryPrimitives.WriteUInt32LittleEndian(new Span<byte>(machine.Host.GetMemoryPointer(DmaOperationAddress, sizeof(uint)), sizeof(uint)), DmaOperation);
            machine.Chip.Write(HollyChip.SB_GDSTAR_addr, Destination);
            machine.Chip.Write(HollyChip.SB_GDLEN_addr, length);
            machine.Chip.Write(HollyChip.SB_GDDIR_addr, direction);
            machine.Chip.Write(HollyChip.SB_GDEN_addr, 1);
            machine.Chip.Write(HollyChip.SB_GDST_addr, 1);
            ready = true;
            return machine;
        }
        finally { if (!ready) machine.Dispose(); }
    }

    private static int Service(HollyTestContext machine) =>
        machine.Host.Events[machine.Chip.G1EventId](0, 0, 0, 0);

    private sealed class Source(byte[] data) : IHollyG1Device
    {
        private int _offset;
        internal bool Pending { get; set; }
        internal int Reads { get; private set; }
        internal int Completions { get; private set; }
        internal int ResponseSize { get; set; } = int.MaxValue;
        internal int EmptyAfterReads { get; set; } = int.MaxValue;
        internal bool IgnoreMaximum { get; set; }
        public bool HasPendingSectors => Pending;
        public uint BufferedDmaBytes => (uint)(data.Length - _offset);
        public uint CurrentReadFad => 0;
        public void Initialize() { }
        public void Reset(bool hard) => _offset = 0;
        public void Terminate() { }
        public uint ReadRegister(uint address, uint size) => 0;
        public void WriteRegister(uint address, uint value, uint size) { }
        public ReadOnlySpan<byte> ReadDma(uint maximumBytes)
        {
            if (Reads++ >= EmptyAfterReads) return [];
            int count = Math.Min(data.Length - _offset, ResponseSize);
            if (!IgnoreMaximum) count = (int)Math.Min((uint)count, maximumBytes);
            var result = data.AsSpan(_offset, count);
            _offset += count;
            return result;
        }
        public void CompleteDma() => Completions++;
    }
}
