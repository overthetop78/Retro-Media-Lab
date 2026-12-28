using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;

/// <summary>Board-owned external routes; the connected chip owns cache and on-chip registers.</summary>
internal sealed class SaturnCpuExternalBus : ISh2Bus, ISh2UnhandledInstructionBus, ISh2ReadWaitBus, ISh2NativeMappedBus
{
    private const int PageCount = 0x1000;
    private const int PageShift = 16;
    private const int PageMask = PageCount - 1;

    private readonly Func<uint, byte>[] _readByte = new Func<uint, byte>[PageCount];
    private readonly Action<uint, byte>[] _writeByte = new Action<uint, byte>[PageCount];
    private readonly Func<uint, ushort>[] _readWord = new Func<uint, ushort>[PageCount];
    private readonly Action<uint, ushort>[] _writeWord = new Action<uint, ushort>[PageCount];
    private readonly Func<uint, uint>[] _readLong = new Func<uint, uint>[PageCount];
    private readonly Action<uint, uint>[] _writeLong = new Action<uint, uint>[PageCount];
    private readonly SaturnMemory? _directMemory;
    private readonly Func<uint, ushort> _fetch;
    private readonly Func<uint, uint> _refill;
    private readonly Func<uint, uint, bool, int, uint> _dma;
    private readonly Func<uint, bool, int> _waitStates;
    private readonly Action<int> _advance;
    private readonly Func<ulong> _nextEvent;
    private readonly Func<int> _cyclesUntilEvent;
    private readonly Func<uint, long> _codeVersion;
    private readonly Action<uint, int> _markCode;
    private readonly Func<uint, bool> _unhandledInstruction;
    private readonly Action<int, int> _acknowledgeInterrupt;
    private readonly Func<uint, int, bool>? _readWait;

    internal SaturnCpuExternalBus(
        Func<uint, ushort> fetch,
        Func<uint, uint> refill,
        Func<uint, uint, bool, int, uint> dma,
        Func<uint, bool, int> waitStates,
        Action<int> advance,
        Func<ulong> nextEvent,
        Func<int> cyclesUntilEvent,
        Func<uint, long> codeVersion,
        Action<uint, int> markCode,
        Func<uint, bool> unhandledInstruction,
        Action<int, int> acknowledgeInterrupt,
        Func<uint, int, bool>? readWait, SaturnMemory? directMemory)
    {
        ArgumentNullException.ThrowIfNull(fetch);
        ArgumentNullException.ThrowIfNull(refill);
        ArgumentNullException.ThrowIfNull(dma);
        ArgumentNullException.ThrowIfNull(waitStates);
        ArgumentNullException.ThrowIfNull(advance);
        ArgumentNullException.ThrowIfNull(nextEvent);
        ArgumentNullException.ThrowIfNull(cyclesUntilEvent);
        ArgumentNullException.ThrowIfNull(codeVersion);
        ArgumentNullException.ThrowIfNull(markCode);
        ArgumentNullException.ThrowIfNull(unhandledInstruction);
        ArgumentNullException.ThrowIfNull(acknowledgeInterrupt);
        _directMemory = directMemory;
        _fetch = fetch;
        _refill = refill;
        _dma = dma;
        _waitStates = waitStates;
        _advance = advance;
        _nextEvent = nextEvent;
        _cyclesUntilEvent = cyclesUntilEvent;
        _codeVersion = codeVersion;
        _markCode = markCode;
        _unhandledInstruction = unhandledInstruction;
        _acknowledgeInterrupt = acknowledgeInterrupt;
        _readWait = readWait;
    }

    internal void FillMemoryArea(int start, int end, Sh2MemoryHandlers handlers)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(start);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(end, PageCount);
        ArgumentOutOfRangeException.ThrowIfLessThan(end, start);
        ArgumentNullException.ThrowIfNull(handlers.ReadByte);
        ArgumentNullException.ThrowIfNull(handlers.WriteByte);
        ArgumentNullException.ThrowIfNull(handlers.ReadWord);
        ArgumentNullException.ThrowIfNull(handlers.WriteWord);
        ArgumentNullException.ThrowIfNull(handlers.ReadLong);
        ArgumentNullException.ThrowIfNull(handlers.WriteLong);
        for (int page = start; page <= end; page++)
        {
            _readByte[page] = handlers.ReadByte;
            _writeByte[page] = handlers.WriteByte;
            _readWord[page] = handlers.ReadWord;
            _writeWord[page] = handlers.WriteWord;
            _readLong[page] = handlers.ReadLong;
            _writeLong[page] = handlers.WriteLong;
        }
    }

    public byte Read8(uint address) => _readByte[(address >> PageShift) & PageMask](address);
    public ushort Read16(uint address) => _readWord[(address >> PageShift) & PageMask](address);
    public uint Read32(uint address) => _readLong[(address >> PageShift) & PageMask](address);
    public void Write8(uint address, byte value) => _writeByte[(address >> PageShift) & PageMask](address, value);
    public void Write16(uint address, ushort value) => _writeWord[(address >> PageShift) & PageMask](address, value);
    public void Write32(uint address, uint value) => _writeLong[(address >> PageShift) & PageMask](address, value);
    public Sh2NativeReadMap GetNativeReadMap() => _directMemory?.WordDataMap() ?? default;

    public bool TryMapInstructionWords(uint address, out ReadOnlyMemory<byte> memory, out uint start)
    {
        memory = _directMemory?.InstructionWords(address) ?? default;
        start = memory.IsEmpty ? 0 : address & ~(uint)(memory.Length - 1);
        return !memory.IsEmpty;
    }

    public bool TryPeekStableByte(uint address, out byte value)
    {
        // Only plain memory, and only while this CPU owns the board's time slice.
        if (_directMemory is not null && ((address >> 20) & 0xff) is 0x00 or 0x02 or (>= 0x60 and <= 0x7f))
        {
            value = Read8(address);
            return true;
        }
        value = 0;
        return false;
    }

    public ushort Fetch16(uint address) => _fetch(address);
    public uint Fetch32(uint address) => _refill(address);
    internal uint AccessDma(uint address, uint data, bool read, int size)
        => _dma(address, data, read, size);
    public byte ReadDma8(uint address) => unchecked((byte)_dma(address, 0, true, 0));
    public ushort ReadDma16(uint address) => unchecked((ushort)_dma(address, 0, true, 1));
    public uint ReadDma32(uint address) => _dma(address, 0, true, 2);
    public bool ReadWaitEnabled => _readWait is not null;
    public bool ShouldWaitForRead(uint address, int bytes)
        => _readWait is not null && (address & 0x0ff00000) == 0x05800000 && _readWait(address, bytes switch
        {
            sizeof(byte) => 0,
            sizeof(ushort) => 1,
            sizeof(uint) => 2,
            _ => throw new ArgumentOutOfRangeException(nameof(bytes))
        });
    public void AcknowledgeInterrupt(int level, int vector) => _acknowledgeInterrupt(level, vector);
    public int WaitStates(uint address, bool write) => _waitStates(address, write);
    public void AdvanceCycles(int cycles) => _advance(cycles);
    public ulong NextEventCycle => _nextEvent();
    public int CyclesUntilEvent => _cyclesUntilEvent();
    public long CodeVersion(uint address) => _codeVersion(address);
    public void MarkCode(uint start, int length) => _markCode(start, length);
    public bool TryHandleUnhandledInstruction(uint instructionAddress) => _unhandledInstruction(instructionAddress);
}
