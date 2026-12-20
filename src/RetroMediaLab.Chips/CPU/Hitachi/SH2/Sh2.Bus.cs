using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

    public sealed class Sh2Bus(
        Sh2Core core,
        Action<int> addCycles,
        Action<int, int> sendInterrupt,
        Action<uint, uint> writeNotify) : ISh2Bus
    {
    public readonly record struct MemoryHandlers(
        Func<uint, byte> ReadByte,
        Action<uint, byte> WriteByte,
        Func<uint, ushort> ReadWord,
        Action<uint, ushort> WriteWord,
        Func<uint, uint> ReadLong,
        Action<uint, uint> WriteLong);

    private static readonly MemoryHandlers Unhandled = new(static _ => 0, static (_, _) => { }, static _ => 0, static (_, _) => { }, static _ => 0, static (_, _) => { });


        public Sh2Bus(Sh2Core core, Action<uint, uint> writeNotify)
            : this(core, cycles => core.State.Cycles = unchecked(core.State.Cycles + (uint)cycles),
                core.SendInterrupt, writeNotify)
        {
        }

        public Sh2Bus(Sh2Core core, Action<uint, uint> writeNotify, Sh1BusConnections sh1)
            : this(core, writeNotify)
        {
            Sh1 = sh1;
        }

        private Sh2Cache? _cache;
        private Func<Sh2State, Sh2Bus, bool, bool>? _bios;
        private bool _biosIsSlave;
        public Sh1BusConnections? Sh1 { get; init; }
        public Func<Sh2Bus, uint, ushort>[] InstructionFetchList { get; set; } = null!;
        public Func<uint, uint> ReadCacheRefill { get; set; } = null!;
        public Func<uint, uint, bool, int, uint> DmaAccess { get; set; } = null!;
        public Action CaptureDmaSlave { get; set; } = null!;
        public ushort ReadDataArrayInstruction(uint address) => core.DataArrayReadWord(address);

        private Sh2ExternalBusConnections _externalBus = null!;
        private Func<uint, int, bool> _checkABusWait = null!;
        private uint _waitAddressMask;
        internal uint WaitAddressMask => _waitAddressMask;
        private uint _waitAddressValue;
        internal uint WaitAddressValue => _waitAddressValue;
        public Sh2Core Core => core;
        public Func<int> ReadDivisionInterruptPriority { get; set; } = () => core.DivisionInterruptPriority;
        private readonly Func<uint, byte>[] _readByteList = new Func<uint, byte>[0x1000];
        private readonly Action<uint, byte>[] _writeByteList = new Action<uint, byte>[0x1000];
        private readonly Func<uint, ushort>[] _readWordList = new Func<uint, ushort>[0x1000];
        private readonly Action<uint, ushort>[] _writeWordList = new Action<uint, ushort>[0x1000];
        private readonly Func<uint, uint>[] _readLongList = new Func<uint, uint>[0x1000];
        private readonly Action<uint, uint>[] _writeLongList = new Action<uint, uint>[0x1000];

        public void Initialize(Sh2ExternalBusConnections externalBus, Func<uint, int, bool> checkABusWait, uint waitAddressMask = 0, uint waitAddressValue = 0)
        {
            _externalBus = externalBus;
            _checkABusWait = checkABusWait;
            _waitAddressMask = waitAddressMask;
            _waitAddressValue = waitAddressValue;
            if (Sh1 is null && core.CacheEmulationEnabled)
                _cache = new Sh2Cache(core, this, externalBus.ReadCacheRefill, addCycles);
        }

        public bool CheckWait(uint address, int size) =>
            Sh2Interpreter.CheckWait(address, size, _checkABusWait, _waitAddressMask, _waitAddressValue);

        public bool CacheEmulationEnabled => core.CacheEmulationEnabled;

        public void SetEmulatedBios(Func<Sh2State, Sh2Bus, bool, bool> bios, bool isSlave)
        {
            _bios = bios;
            _biosIsSlave = isSlave;
        }

        internal bool HandleBiosFunction(Sh2State state) =>
            _bios?.Invoke(state, this, _biosIsSlave) == true;

        public void ExecuteSh2Peripherals(uint cycles)
        {
            core.FrtExec(cycles);
            core.WdtExec(cycles);
            core.Sh2DmaExec(cycles, _externalBus, _checkABusWait, sendInterrupt, writeNotify);
        }

        public void InputCaptureWriteWord(uint address, ushort value) =>
            core.InputCaptureWriteWord();

        public byte Read8(uint address) =>
            Sh1 is { } sh1 ? sh1.Read8(address) :
            _cache is null ? MappedMemoryReadByteNocache(address) : _cache.CacheMemoryReadByte(address);

        public ushort Read16(uint address) =>
            Sh1 is { } sh1 ? sh1.Read16(address) :
            _cache is null ? MappedMemoryReadWordNocache(address) : _cache.CacheMemoryReadWord(address);

        public uint Read32(uint address) =>
            Sh1 is { } sh1 ? sh1.Read32(address) :
            _cache is null ? MappedMemoryReadLongNocache(address) : _cache.CacheMemoryReadLong(address);

        public void Write8(uint address, byte value)
        {
            if (Sh1 is { } sh1)
                sh1.Write8(address, value);
            else if (_cache is null)
                MappedMemoryWriteByteNocache(address, value);
            else
                _cache.CacheMemoryWriteByte(address, value);
        }

        public void Write16(uint address, ushort value)
        {
            if (Sh1 is { } sh1)
                sh1.Write16(address, value);
            else if (_cache is null)
                MappedMemoryWriteWordNocache(address, value);
            else
                _cache.CacheMemoryWriteWord(address, value);
        }

        public void Write32(uint address, uint value)
        {
            if (Sh1 is { } sh1)
                sh1.Write32(address, value);
            else if (_cache is null)
                MappedMemoryWriteLongNocache(address, value);
            else
                _cache.CacheMemoryWriteLong(address, value);
        }

        public void FillMemoryArea(int start, int end, MemoryHandlers handlers)
        {
            for (int index = start; index <= end; index++)
            {
                _readByteList[index] = handlers.ReadByte;
                _readWordList[index] = handlers.ReadWord;
                _readLongList[index] = handlers.ReadLong;
                _writeByteList[index] = handlers.WriteByte;
                _writeWordList[index] = handlers.WriteWord;
                _writeLongList[index] = handlers.WriteLong;
            }
        }

        public byte MappedMemoryReadByteNocache(uint address)
        {
            switch (address >> 29)
            {
                case 0:
                case 1:
                case 5:
                    return _readByteList[(address >> 16) & 0xFFF](address);
                case 4:
                case 6:
                    return core.DataArrayReadByte(address);
                case 7:
                    if (address >= 0xFFFFFE00)
                        return core.OnChipReadByte(address & 0x1FF);
                    break;
                default:
                    return Unhandled.ReadByte(address);
            }

            return 0;
        }

        public void MappedMemoryWriteByteNocache(uint address, byte value)
        {
            switch (address >> 29)
            {
                case 0:
                case 1:
                case 5:
                    _writeByteList[(address >> 16) & 0xFFF](address, value);
                    return;
                case 4:
                case 6:
                    core.DataArrayWriteByte(address, value);
                    return;
                case 7:
                    if (address >= 0xFFFFFE00)
                        core.OnChipWriteByte(address & 0x1FF, value);
                    return;
                default:
                    Unhandled.WriteByte(address, value);
                    return;
            }
        }

        public ushort MappedMemoryReadWordNocache(uint address)
        {
            switch (address >> 29)
            {
                case 0:
                case 1:
                case 5:
                    return _readWordList[(address >> 16) & 0xFFF](address);
                case 4:
                case 6:
                    return core.DataArrayReadWord(address);
                case 7:
                    if (address >= 0xFFFFFE00)
                        return core.OnChipReadWord(address & 0x1FF);
                    break;
                default:
                    return Unhandled.ReadWord(address);
            }

            return 0;
        }

        public void MappedMemoryWriteWordNocache(uint address, ushort value)
        {
            switch (address >> 29)
            {
                case 0:
                case 1:
                case 5:
                    _writeWordList[(address >> 16) & 0xFFF](address, value);
                    return;
                case 4:
                case 6:
                    core.DataArrayWriteWord(address, value);
                    return;
                case 7:
                    if (address >= 0xFFFFFE00)
                        core.OnChipWriteWord(address & 0x1FF, value);
                    return;
                default:
                    Unhandled.WriteWord(address, value);
                    return;
            }
        }

        public uint MappedMemoryReadLongNocache(uint address)
        {
            switch (address >> 29)
            {
                case 0:
                case 1:
                case 5:
                    return _readLongList[(address >> 16) & 0xFFF](address);
                case 3:
                    return core.AddressArrayReadLong(address);
                case 4:
                case 6:
                    return core.DataArrayReadLong(address);
                case 7:
                    if (address >= 0xFFFFFE00)
                        return core.OnChipReadLong(address & 0x1FF);
                    break;
                default:
                    return Unhandled.ReadLong(address);
            }

            return 0;
        }

        public void MappedMemoryWriteLongNocache(uint address, uint value)
        {
            switch (address >> 29)
            {
                case 0:
                case 1:
                case 5:
                    _writeLongList[(address >> 16) & 0xFFF](address, value);
                    return;
                case 2:
                    return;
                case 3:
                    core.AddressArrayWriteLong(address, value);
                    return;
                case 4:
                case 6:
                    core.DataArrayWriteLong(address, value);
                    return;
                case 7:
                    if (address >= 0xFFFFFE00)
                        core.OnChipWriteLong(address & 0x1FF, value, this, sendInterrupt, writeNotify);
                    return;
                default:
                    Unhandled.WriteLong(address, value);
                    return;
            }
        }
    }
