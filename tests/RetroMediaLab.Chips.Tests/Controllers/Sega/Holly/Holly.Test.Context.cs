using System.Buffers.Binary;
using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Timing;
using RetroMediaLab.Chips.Controllers.Sega.Holly;
using HollyChip = RetroMediaLab.Chips.Controllers.Sega.Holly.Holly;

namespace RetroMediaLab.Chips.Tests.Controllers.Sega.Holly;

internal sealed class HollyTestContext : IDisposable
{
    internal HollyTestHost Host { get; } = new();
    internal HollyTestGraphics Graphics { get; } = new();
    internal HollyTestMaple Maple { get; } = new();
    internal HollyChip Chip { get; }

    internal HollyTestContext() => Chip = new(Host, Graphics, Maple);

    public void Dispose() => Chip.Dispose();
}

internal sealed unsafe class HollyTestHost : IHollyHost, IHollyCpuDma
{
    private const int MemorySize = 64 * 1024;
    private readonly byte[] _memory = GC.AllocateArray<byte>(MemorySize, pinned: true);
    private int _nextEvent;
    internal Dictionary<int, ChipSchedulerCallback> Events { get; } = [];
    internal Dictionary<int, int> Requests { get; } = [];
    internal Dictionary<HollyInterruptLevel, bool> Interrupts { get; } = new()
    {
        [HollyInterruptLevel.Level2] = false,
        [HollyInterruptLevel.Level4] = false,
        [HollyInterruptLevel.Level6] = false
    };
    internal Action<HollyInterruptId, bool, bool>? ExternalInterrupt { get; private set; }
    internal Action<bool>? SoundInterrupt { get; private set; }
    internal ChipSchedulerCallback? Channel2Service { get; private set; }
    internal bool FailInitialization { get; set; }
    internal int ReadCount { get; private set; }
    internal uint LastRead { get; private set; }
    internal Action<HollyInterruptLevel, bool>? PendingChanged { get; set; }
    public IHollyCpuDma Dma => this;
    public uint[] Registers { get; } = new uint[32];
    public int Channel2ScheduleId => 32;
    public bool Channel2StopRequested { get; set; }
    public bool HasSecondaryInterruptBank => false;
    public uint Frequency => 200_000_000;
    public int ServiceQuantum => 448;
    public byte* Ram { get { fixed (byte* pointer = _memory) return pointer; } }
    public uint RamSize => MemorySize;
    public uint RamMask => MemorySize - 1;
    public byte* GetMemoryPointer(uint address, uint size) => Ram + (address & RamMask);
    public uint Read32WithoutMmu(uint address)
    {
        ReadCount++;
        LastRead = address;
        return BinaryPrimitives.ReadUInt32LittleEndian(_memory.AsSpan((int)(address & RamMask)));
    }
    public void CopyBlockWithoutMmu(uint destination, uint source, uint size) =>
        new ReadOnlySpan<byte>(GetMemoryPointer(source, size), (int)size).CopyTo(new Span<byte>(GetMemoryPointer(destination, size), (int)size));
    public void WriteBlockWithoutMmu(uint address, uint* source, uint size) =>
        new ReadOnlySpan<byte>(source, (int)size).CopyTo(new Span<byte>(GetMemoryPointer(address, size), (int)size));
    public int Register(int tag, ChipSchedulerCallback callback) { int id = _nextEvent++; Events.Add(id, callback); return id; }
    public void Request(int id, int cycles) => Requests[id] = cycles;
    public void Unregister(int id) { Events.Remove(id); Requests.Remove(id); }
    public void SetPending(HollyInterruptLevel level, bool pending)
    {
        Interrupts[level] = pending;
        PendingChanged?.Invoke(level, pending);
    }
    public void RequestReset() { }
    public void Verify(bool condition) => Assert.True(condition);
    public void Fail(string message) => throw new InvalidOperationException(message);
    public void InitializeSystemPorts() { if (FailInitialization) throw new InvalidOperationException(); }
    public void ResetSystemPorts(bool hard) { }
    public void TerminateSystemPorts() { }
    public void BindSoundInterrupt(Action<bool>? callback) => SoundInterrupt = callback;
    public void BindExternalInterrupts(Action<HollyInterruptId, bool, bool>? callback, Action? inputLatch, Action? vblankOut) => ExternalInterrupt = callback;
    public void SynchronizeExternalInterrupts() { }
    public void BindChannel2Service(ChipSchedulerCallback? service) => Channel2Service = service;
}

internal sealed unsafe class HollyTestGraphics : IHollyPvrDevice
{
    internal List<byte> SortData { get; } = [];
    internal uint[]? Modes { get; private set; }
    public void BindTextureAccessModes(uint[] registers, int firstRegister) => Modes = registers;
    public void UnbindTextureAccessModes(uint[] registers) { if (ReferenceEquals(Modes, registers)) Modes = null; }
    public void WriteTa(uint address, MemoryBurst32* data, uint count) { }
    public void SubmitSort(MemoryBurst32* data, uint count) =>
        SortData.AddRange(new ReadOnlySpan<byte>(data, checked((int)count * sizeof(MemoryBurst32))).ToArray());
    public void WriteTexture32(uint address, uint value) { }
}

internal sealed class HollyTestMaple : IHollyMapleBus
{
    internal IHollyMapleDevice? Device { get; set; }
    public IHollyMapleDevice? ResolveDevice(uint bus, uint recipient, out uint port) { port = 0; return Device; }
    public IHollyMapleDevice? GetMainDevice(uint bus) => null;
    public void PrepareTransfer() { }
    public void Reset(bool hard) { }
    public void Terminate() { }
}
