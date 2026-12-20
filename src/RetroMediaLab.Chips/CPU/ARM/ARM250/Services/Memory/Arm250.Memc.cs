using System.Buffers.Binary;
using Arm250MemcConstants = RetroMediaLab.Chips.CPU.ARM.ARM250.Constants.Arm250MemcConstants;

namespace RetroMediaLab.Chips.CPU.ARM.ARM250.Services;

public sealed partial class Arm250
{

    /// <summary>MEMC : CAM, protections, DRAM et générateurs d'adresses DMA.</summary>
    /// <remarks>Les cycles et l'arbitrage du bus appartiennent à la carte. La ROM est empruntée.
    /// Les registres MEMC/CAM reçoivent l'adresse du transfert ARM, pas son mot de données.</remarks>
    private sealed partial class MemoryController
        : RetroMediaLab.Chips.CPU.ARM.ARM250.Interfaces.IArm250Memory
    {
        private readonly int[]?[] _ramHighIndexes =
            new int[ Arm250MemcConstants.MaximumPageShift - Arm250MemcConstants.MinimumPageShift + 1 ][];

        private int[] _ramHighIndex = null!;

        private readonly ReadOnlyMemory<byte> _rom;
        private readonly byte[] _ram;
        private readonly int _controllerCount;
        private readonly int _bytesPerController;
        private readonly int _dramColumnBits;
        private readonly uint _dramColumnMask;
        private readonly uint _dramRowMask;
        private readonly int[] _logicalSlots = new int[Arm250MemcConstants.LogicalPageCount];
        private readonly uint[] _camWords = new uint[Arm250MemcConstants.PhysicalPageCount];
        private readonly bool[] _camValid = new bool[Arm250MemcConstants.PhysicalPageCount];
        private readonly int[] _camLogical = new int[Arm250MemcConstants.PhysicalPageCount];
        private readonly uint[] _camPhysical = new uint[Arm250MemcConstants.PhysicalPageCount];
        private bool _bootLowSeen;
        private uint _videoInit;
        private uint _videoStart;
        private uint _videoEnd;
        private uint _videoPointer;
        private uint _cursorInit;
        private uint _cursorPointer;
        private uint _soundStart;
        private uint _soundEnd;
        private uint _soundCurrentStart;
        private uint _soundCurrentEnd;
        private uint _soundPointer;
        private bool _soundStartWritten;
        private bool _soundEndWritten;
        private bool _soundNextValid;
        private bool _soundInterrupt;

        public MemoryController(int ramBytes, ReadOnlyMemory<byte> rom)
        {
            if (ramBytes < Arm250MemcConstants.MinimumRamBytes || ramBytes > Arm250MemcConstants.ControllerBytes * Arm250MemcConstants.MaximumControllers ||
                (ramBytes < Arm250MemcConstants.ControllerBytes ? !System.Numerics.BitOperations.IsPow2(ramBytes) : ramBytes % Arm250MemcConstants.ControllerBytes != 0))
                throw new ArgumentOutOfRangeException(nameof(ramBytes));
            if (rom.IsEmpty || rom.Length % Arm250MemcConstants.WordBytes != 0) throw new ArgumentException(nameof(rom));
            _rom = rom;
            _ram = new byte[ramBytes];
            _controllerCount = Math.Max(1, ramBytes / Arm250MemcConstants.ControllerBytes);
            _bytesPerController = Math.Min(ramBytes, Arm250MemcConstants.ControllerBytes);
            _dramColumnBits = _bytesPerController <= Arm250MemcConstants.Megabyte ? Arm250MemcConstants.DramSmallColumnBits : Arm250MemcConstants.DramLargeColumnBits;
            _dramColumnMask = (1u << _dramColumnBits) - 1;
            var rowBits = _bytesPerController < Arm250MemcConstants.Megabyte ? Arm250MemcConstants.DramSmallRowBits :
                _bytesPerController < Arm250MemcConstants.ControllerBytes ? Arm250MemcConstants.DramMediumRowBits : Arm250MemcConstants.DramLargeRowBits;
            _dramRowMask = (1u << rowBits) - 1;
            Reset(cold: true);
        }

        public uint Control { get; private set; }
        public bool BootRomMapped { get; private set; }
        public int RamBytes => _ram.Length;
        public int PageShift => Arm250MemcConstants.MinimumPageShift + (int)((Control >> Arm250MemcConstants.PageSizeShift) & Arm250MemcConstants.PageSizeMask);
        public bool VideoDmaEnabled => (Control & Arm250MemcConstants.VideoDmaEnable) != 0;
        public bool SoundDmaEnabled => (Control & Arm250MemcConstants.SoundDmaEnable) != 0;
        public bool CursorEnabled { get; private set; }
        public bool SoundInterrupt => _soundInterrupt;
        public uint VideoPointer => _videoPointer;
        public uint SoundPointer => _soundPointer;
        public Action<bool>? SoundInterruptChanged { get; set; }

        public void Reset(bool cold)
        {
            if (cold)
            {
                Array.Clear(_ram);
                Array.Clear(_camValid);
                _videoInit = _videoStart = _videoEnd = _videoPointer = 0;
                _cursorInit = _cursorPointer = 0;
                _soundStart = _soundEnd = _soundCurrentStart = _soundCurrentEnd = _soundPointer = 0;
                Control = 0;
                CursorEnabled = false;
            }
            // RESET ne modifie pas l'autorisation vidéo/curseur, mais coupe le son et le mode OS.
            Control &= Arm250MemcConstants.VideoDmaEnable;
            _soundStartWritten = _soundEndWritten = _soundNextValid = false;
            BootRomMapped = true;
            _bootLowSeen = false;
            RebuildCam();
            _soundInterrupt = true;
            SoundInterruptChanged?.Invoke(true);
        }

        public void ObserveCpuAddress(uint address)
        {
            if (!BootRomMapped) return;
            if ((address & Arm250MemcConstants.BootLowAddressMask) == 0) _bootLowSeen = true;
            else if (_bootLowSeen && (address & Arm250MemcConstants.PhysicalBase) != 0) BootRomMapped = false;
        }

        public bool TryReadLogicalWord(uint address, bool user, out uint value)
        {
            ObserveCpuAddress(address);
            if (BootRomMapped) { value = ReadRomWord(address); return true; }
            if (!Translate(address, user, false, out var physical)) { value = 0; return false; }
            value = ReadPhysicalWord(physical);
            return true;
        }

        public bool TryReadLogicalByte(uint address, bool user, out byte value)
        {
            ObserveCpuAddress(address);
            if (BootRomMapped) { value = ReadRomByte(address); return true; }
            if (!Translate(address, user, false, out var physical)) { value = 0; return false; }
            value = ReadPhysicalByte(physical);
            return true;
        }

        public bool TryWriteLogicalWord(uint address, uint value, bool user)
        {
            ObserveCpuAddress(address);
            if (BootRomMapped) return true;
            if (!Translate(address, user, true, out var physical)) return false;
            WritePhysicalWord(physical, value);
            return true;
        }

        public bool TryWriteLogicalByte(uint address, byte value, bool user)
        {
            ObserveCpuAddress(address);
            if (BootRomMapped) return true;
            if (!Translate(address, user, true, out var physical)) return false;
            WritePhysicalByte(physical, value);
            return true;
        }

        private bool Translate(uint address, bool user, bool write, out uint physical)
        {
            physical = 0;
            if (address >= Arm250MemcConstants.LogicalLimit) return false;
            var slot = _logicalSlots[address >> PageShift];
            if (slot == Arm250MemcConstants.Unmapped) return false;
            var protection = (_camWords[slot] >> Arm250MemcConstants.CamProtectionShift) & Arm250MemcConstants.CamProtectionMask;
            if (user)
            {
                var os = (Control & Arm250MemcConstants.OsModeEnable) != 0;
                var allowed = protection switch
                {
                    0 => true,
                    1 => os || !write,
                    _ => os && !write
                };
                if (!allowed) return false;
            }
            physical = _camPhysical[slot] + (address & ((1u << PageShift) - 1));
            return true;
        }

        private int RamIndex(uint physical)
        {
            physical &= Arm250MemcConstants.PhysicalLimit - Arm250MemcConstants.PhysicalBase - 1;

            var high = _ramHighIndex[
                physical >> Arm250MemcConstants.MinimumPageShift];

            if (high == Arm250MemcConstants.Unmapped)
                return Arm250MemcConstants.Unmapped;

            var lowRow =
                (physical & Arm250MemcConstants.DramAddressLowRowMask) <<
                (_dramColumnBits + Arm250MemcConstants.DramCasBits - Arm250MemcConstants.DramRowShift);

            return high |
                   (int)lowRow |
                   (int)(physical & Arm250MemcConstants.DramAddressLowMask);
        }

        private void RefreshRamAddressing()
        {
            var size = PageShift - Arm250MemcConstants.MinimumPageShift;

            var indexes = _ramHighIndexes[size];

            if (indexes is null)
            {
                indexes = new int[Arm250MemcConstants.DramAddressHighCount];

                for (var index = 0; index < indexes.Length; index++)
                {
                    indexes[index] = RamIndexUncached(
                        (uint)index << Arm250MemcConstants.MinimumPageShift);
                }

                _ramHighIndexes[size] = indexes;
            }

            _ramHighIndex = indexes;
        }

        private int RamIndexUncached(uint physical)
        {
            physical &= Arm250MemcConstants.PhysicalLimit - Arm250MemcConstants.PhysicalBase - 1;
            var controller = (int)(physical / Arm250MemcConstants.ControllerBytes);
            if (controller >= _controllerCount) return Arm250MemcConstants.Unmapped;
            var offset = physical % Arm250MemcConstants.ControllerBytes;
            var size = PageShift - Arm250MemcConstants.MinimumPageShift;
            var row = (offset >> Arm250MemcConstants.DramRowShift) & ((1u << (Arm250MemcConstants.DramSmallRowBits + (size == 0 ? 0 : size == 3 ? 2 : 1))) - 1);
            var column = (offset >> Arm250MemcConstants.DramColumnLowShift) & Arm250MemcConstants.DramColumnLowMask;
            if (size == 0) column |= (offset >> Arm250MemcConstants.DramColumnMiddleShift) & Arm250MemcConstants.DramColumnFourKMask;
            else
            {
                column |= (offset >> Arm250MemcConstants.DramColumnBitTwoShift) & Arm250MemcConstants.DramColumnBitTwo;
                column |= (offset >> Arm250MemcConstants.DramColumnMiddleShift) & (size == 3 ? Arm250MemcConstants.DramColumnThirtyTwoKMask : Arm250MemcConstants.DramColumnEightKMask);
                if (size >= 2) column |= (offset >> Arm250MemcConstants.DramColumnHighShift) & Arm250MemcConstants.DramColumnBitNine;
                if (size == 3) column |= (offset >> Arm250MemcConstants.DramColumnBitThreeShift) & Arm250MemcConstants.DramColumnBitThree;
            }
            return controller * _bytesPerController + (int)(((row & _dramRowMask) << (_dramColumnBits + Arm250MemcConstants.DramCasBits)) |
                ((column & _dramColumnMask) << Arm250MemcConstants.DramCasBits) | (offset & Arm250MemcConstants.DramCasMask));
        }

        public uint ReadPhysicalWord(uint physical)
        {
            var index = RamIndex(physical & ~(uint)(Arm250MemcConstants.WordBytes - 1));
            return index == Arm250MemcConstants.Unmapped ? Arm250MemcConstants.OpenBusWord : BinaryPrimitives.ReadUInt32LittleEndian(_ram.AsSpan(index, Arm250MemcConstants.WordBytes));
        }

        public byte ReadPhysicalByte(uint physical)
        {
            var index = RamIndex(physical);
            return index == Arm250MemcConstants.Unmapped ? Arm250MemcConstants.OpenBusByte : _ram[index];
        }

        public void WritePhysicalWord(uint physical, uint value)
        {
            var index = RamIndex(physical & ~(uint)(Arm250MemcConstants.WordBytes - 1));
            if (index != Arm250MemcConstants.Unmapped) BinaryPrimitives.WriteUInt32LittleEndian(_ram.AsSpan(index, Arm250MemcConstants.WordBytes), value);
        }

        public void WritePhysicalByte(uint physical, byte value)
        {
            var index = RamIndex(physical);
            if (index != Arm250MemcConstants.Unmapped) _ram[index] = value;
        }

        public uint ReadRomWord(uint address) => BinaryPrimitives.ReadUInt32LittleEndian(
            _rom.Span.Slice((int)((address & Arm250MemcConstants.RomOffsetMask & ~(uint)(Arm250MemcConstants.WordBytes - 1)) % (uint)_rom.Length), Arm250MemcConstants.WordBytes));

        public byte ReadRomByte(uint address) => _rom.Span[(int)((address & Arm250MemcConstants.RomOffsetMask) % (uint)_rom.Length)];

        public int RomCycles(uint address, bool sequential)
        {
            var shift = address >= Arm250MemcConstants.HighRomBase || BootRomMapped ? Arm250MemcConstants.RomHighTimingShift : Arm250MemcConstants.RomLowTimingShift;
            return ((Control >> shift) & Arm250MemcConstants.RomTimingMask) switch
            {
                0 => Arm250MemcConstants.RomTiming450Ns,
                1 => Arm250MemcConstants.RomTiming325Ns,
                2 => Arm250MemcConstants.RomTiming200Ns,
                _ => sequential ? Arm250MemcConstants.RomTimingNibble : Arm250MemcConstants.RomTiming200Ns
            };
        }

        public void WriteCam(uint address)
        {
            var controller = (int)((address >> Arm250MemcConstants.CamControllerLowShift) & 1);
            if (PageShift != Arm250MemcConstants.MinimumPageShift) controller |= (int)((address >> Arm250MemcConstants.CamControllerHighShift) & 1) << 1;
            if (controller >= _controllerCount) return;
            var slot = controller * Arm250MemcConstants.PhysicalPagesPerController + (int)(address & Arm250MemcConstants.CamPhysicalMask);
            if (_camValid[slot] && _logicalSlots[_camLogical[slot]] == slot) _logicalSlots[_camLogical[slot]] = Arm250MemcConstants.Unmapped;
            _camWords[slot] = address;
            _camValid[slot] = true;
            DecodeCam(slot);
        }

        private void DecodeCam(int slot)
        {
            var word = _camWords[slot];
            var size = PageShift - Arm250MemcConstants.MinimumPageShift;
            var page = (word & Arm250MemcConstants.CamPhysicalMask) >> size;
            if (size == 1) page |= (word & 1) << 6;
            else if (size == 2) page |= (word & 3) << 5;
            else if (size == 3) page |= ((word & 1) << 4) | ((word & 2) << 5) | ((word & 4) << 3);
            var high = ((word >> Arm250MemcConstants.CamLogicalHighShift) & Arm250MemcConstants.CamLogicalHighMask) << (11 - size);
            var logical = (int)(((word >> PageShift) & ((1u << (11 - size)) - 1)) | high);
            _camLogical[slot] = logical;
            _camPhysical[slot] = (uint)(slot / Arm250MemcConstants.PhysicalPagesPerController * Arm250MemcConstants.ControllerBytes) + (page << PageShift);
            _logicalSlots[logical] = slot;
        }

        private void RebuildCam()
        {
            RefreshRamAddressing();

            Array.Fill(_logicalSlots, Arm250MemcConstants.Unmapped);

            for (var slot = 0; slot < _camValid.Length; slot++)
            {
                if (_camValid[slot])
                    DecodeCam(slot);
            }
        }

        public void WriteRegister(uint address)
        {
            var dma = ((address >> Arm250MemcConstants.DmaInputShift) & Arm250MemcConstants.DmaInputMask) << Arm250MemcConstants.DmaAddressShift;
            switch ((address >> Arm250MemcConstants.RegisterShift) & Arm250MemcConstants.RegisterMask)
            {
                case Arm250MemcConstants.VideoInitRegister: _videoInit = dma; break;
                case Arm250MemcConstants.VideoStartRegister: _videoStart = dma; break;
                case Arm250MemcConstants.VideoEndRegister: _videoEnd = dma; break;
                case Arm250MemcConstants.CursorInitRegister: _cursorInit = dma; CursorEnabled = true; break;
                case Arm250MemcConstants.SoundStartRegister:
                    _soundStart = dma;
                    _soundStartWritten = true;
                    _soundNextValid = _soundEndWritten;
                    SetSoundInterrupt(false);
                    break;
                case Arm250MemcConstants.SoundEndRegister:
                    _soundEnd = dma;
                    _soundEndWritten = true;
                    _soundNextValid = _soundStartWritten;
                    break;
                case Arm250MemcConstants.SoundPointerRegister:
                    SwitchSoundBuffer();
                    break;
                case Arm250MemcConstants.ControlRegister:
                    var previousShift = PageShift;
                    Control = address & Arm250MemcConstants.ControlMask;
                    if (previousShift != PageShift) RebuildCam();
                    if (!VideoDmaEnabled) CursorEnabled = false;
                    break;
            }
        }

        public void BeginVideoFrame()
        {
            _videoPointer = _videoInit;
        }

        public void BeginCursorFrame() => _cursorPointer = _cursorInit;

        public void ReadVideoBurst(Span<uint> words)
        {
            ReadDmaBurst(_videoPointer, words);
            _videoPointer = (_videoPointer + Arm250MemcConstants.DmaBurstBytes) & Arm250MemcConstants.DmaAddressMask;
            if (_videoPointer > _videoEnd) _videoPointer = _videoStart;
        }

        public void ReadCursorBurst(Span<uint> words)
        {
            ReadDmaBurst(_cursorPointer, words);
            _cursorPointer = (_cursorPointer + Arm250MemcConstants.DmaBurstBytes) & Arm250MemcConstants.DmaAddressMask;
        }

        public void ReadSoundBurst(Span<uint> words)
        {
            ReadDmaBurst(_soundPointer, words);
            _soundPointer = (_soundPointer + Arm250MemcConstants.DmaBurstBytes) & Arm250MemcConstants.DmaAddressMask;
            if (_soundPointer <= _soundCurrentEnd) return;
            if (_soundNextValid) SwitchSoundBuffer();
            else { _soundPointer = _soundCurrentStart; SetSoundInterrupt(true); }
        }

        private void ReadDmaBurst(uint pointer, Span<uint> words)
        {
            if (words.Length != Arm250MemcConstants.DmaBurstBytes / Arm250MemcConstants.WordBytes) throw new ArgumentException(nameof(words));
            for (var index = 0; index < words.Length; index++) words[index] = ReadPhysicalWord(pointer + (uint)(index * Arm250MemcConstants.WordBytes));
        }

        private void SwitchSoundBuffer()
        {
            _soundCurrentStart = _soundPointer = _soundStart;
            _soundCurrentEnd = _soundEnd;
            _soundStartWritten = _soundEndWritten = _soundNextValid = false;
            SetSoundInterrupt(true);
        }

        private void SetSoundInterrupt(bool active)
        {
            if (_soundInterrupt == active) return;
            _soundInterrupt = active;
            SoundInterruptChanged?.Invoke(active);
        }
    }

}
