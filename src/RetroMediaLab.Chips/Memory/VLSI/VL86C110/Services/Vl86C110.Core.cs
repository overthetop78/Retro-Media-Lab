using System.Buffers.Binary;
using Vl86C110Constants = RetroMediaLab.Chips.Memory.VLSI.VL86C110.Constants.Vl86C110Constants;

namespace RetroMediaLab.Chips.Memory.VLSI.VL86C110.Services;

/// <summary>MEMC : CAM, protections, DRAM et générateurs d'adresses DMA.</summary>
/// <remarks>Les cycles et l'arbitrage du bus appartiennent à la carte. La ROM est empruntée.
/// Les registres MEMC/CAM reçoivent l'adresse du transfert ARM, pas son mot de données.</remarks>
public sealed partial class Vl86C110
{
    private readonly int[]?[] _ramHighIndexes =
        new int[ Vl86C110Constants.MaximumPageShift - Vl86C110Constants.MinimumPageShift + 1 ][];

    private int[] _ramHighIndex = null!;

    private readonly ReadOnlyMemory<byte> _rom;
    private readonly byte[] _ram;
    private readonly int _controllerCount;
    private readonly int _bytesPerController;
    private readonly int _dramColumnBits;
    private readonly uint _dramColumnMask;
    private readonly uint _dramRowMask;
    private readonly int[] _logicalSlots = new int[Vl86C110Constants.LogicalPageCount];
    private readonly uint[] _camWords = new uint[Vl86C110Constants.PhysicalPageCount];
    private readonly bool[] _camValid = new bool[Vl86C110Constants.PhysicalPageCount];
    private readonly int[] _camLogical = new int[Vl86C110Constants.PhysicalPageCount];
    private readonly uint[] _camPhysical = new uint[Vl86C110Constants.PhysicalPageCount];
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

    public Vl86C110(int ramBytes, ReadOnlyMemory<byte> rom)
    {
        if (ramBytes < Vl86C110Constants.MinimumRamBytes || ramBytes > Vl86C110Constants.ControllerBytes * Vl86C110Constants.MaximumControllers ||
            (ramBytes < Vl86C110Constants.ControllerBytes ? !System.Numerics.BitOperations.IsPow2(ramBytes) : ramBytes % Vl86C110Constants.ControllerBytes != 0))
            throw new ArgumentOutOfRangeException(nameof(ramBytes));
        if (rom.IsEmpty || rom.Length % Vl86C110Constants.WordBytes != 0) throw new ArgumentException(nameof(rom));
        _rom = rom;
        _ram = new byte[ramBytes];
        _controllerCount = Math.Max(1, ramBytes / Vl86C110Constants.ControllerBytes);
        _bytesPerController = Math.Min(ramBytes, Vl86C110Constants.ControllerBytes);
        _dramColumnBits = _bytesPerController <= Vl86C110Constants.Megabyte ? Vl86C110Constants.DramSmallColumnBits : Vl86C110Constants.DramLargeColumnBits;
        _dramColumnMask = (1u << _dramColumnBits) - 1;
        var rowBits = _bytesPerController < Vl86C110Constants.Megabyte ? Vl86C110Constants.DramSmallRowBits :
            _bytesPerController < Vl86C110Constants.ControllerBytes ? Vl86C110Constants.DramMediumRowBits : Vl86C110Constants.DramLargeRowBits;
        _dramRowMask = (1u << rowBits) - 1;
        Reset(cold: true);
    }

    public uint Control { get; private set; }
    public bool BootRomMapped { get; private set; }
    public int RamBytes => _ram.Length;
    public int PageShift => Vl86C110Constants.MinimumPageShift + (int)((Control >> Vl86C110Constants.PageSizeShift) & Vl86C110Constants.PageSizeMask);
    public bool VideoDmaEnabled => (Control & Vl86C110Constants.VideoDmaEnable) != 0;
    public bool SoundDmaEnabled => (Control & Vl86C110Constants.SoundDmaEnable) != 0;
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
        Control &= Vl86C110Constants.VideoDmaEnable;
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
        if ((address & Vl86C110Constants.BootLowAddressMask) == 0) _bootLowSeen = true;
        else if (_bootLowSeen && (address & Vl86C110Constants.PhysicalBase) != 0) BootRomMapped = false;
    }

    /// <summary>Lecture sans modification du mapping de démarrage ni avancement du bus.</summary>
    public bool TryPeekLogicalWord(uint address, bool user, out uint value)
    {
        if (BootRomMapped) { value = ReadRomWord(address); return true; }
        if (!Translate(address, user, false, out var physical)) { value = 0; return false; }
        value = ReadPhysicalWord(physical);
        return true;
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
        if (address >= Vl86C110Constants.LogicalLimit) return false;
        var slot = _logicalSlots[address >> PageShift];
        if (slot == Vl86C110Constants.Unmapped) return false;
        var protection = (_camWords[slot] >> Vl86C110Constants.CamProtectionShift) & Vl86C110Constants.CamProtectionMask;
        if (user)
        {
            var os = (Control & Vl86C110Constants.OsModeEnable) != 0;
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
        physical &= Vl86C110Constants.PhysicalLimit - Vl86C110Constants.PhysicalBase - 1;

        var high = _ramHighIndex[
            physical >> Vl86C110Constants.MinimumPageShift];

        if (high == Vl86C110Constants.Unmapped)
            return Vl86C110Constants.Unmapped;

        var lowRow =
            (physical & Vl86C110Constants.DramAddressLowRowMask) <<
            (_dramColumnBits + Vl86C110Constants.DramCasBits - Vl86C110Constants.DramRowShift);

        return high |
               (int)lowRow |
               (int)(physical & Vl86C110Constants.DramAddressLowMask);
    }

    private void RefreshRamAddressing()
    {
        var size = PageShift - Vl86C110Constants.MinimumPageShift;

        var indexes = _ramHighIndexes[size];

        if (indexes is null)
        {
            indexes = new int[Vl86C110Constants.DramAddressHighCount];

            for (var index = 0; index < indexes.Length; index++)
            {
                indexes[index] = RamIndexUncached(
                    (uint)index << Vl86C110Constants.MinimumPageShift);
            }

            _ramHighIndexes[size] = indexes;
        }

        _ramHighIndex = indexes;
    }

    private int RamIndexUncached(uint physical)
    {
        physical &= Vl86C110Constants.PhysicalLimit - Vl86C110Constants.PhysicalBase - 1;
        var controller = (int)(physical / Vl86C110Constants.ControllerBytes);
        if (controller >= _controllerCount) return Vl86C110Constants.Unmapped;
        var offset = physical % Vl86C110Constants.ControllerBytes;
        var size = PageShift - Vl86C110Constants.MinimumPageShift;
        var row = (offset >> Vl86C110Constants.DramRowShift) & ((1u << (Vl86C110Constants.DramSmallRowBits + (size == 0 ? 0 : size == 3 ? 2 : 1))) - 1);
        var column = (offset >> Vl86C110Constants.DramColumnLowShift) & Vl86C110Constants.DramColumnLowMask;
        if (size == 0) column |= (offset >> Vl86C110Constants.DramColumnMiddleShift) & Vl86C110Constants.DramColumnFourKMask;
        else
        {
            column |= (offset >> Vl86C110Constants.DramColumnBitTwoShift) & Vl86C110Constants.DramColumnBitTwo;
            column |= (offset >> Vl86C110Constants.DramColumnMiddleShift) & (size == 3 ? Vl86C110Constants.DramColumnThirtyTwoKMask : Vl86C110Constants.DramColumnEightKMask);
            if (size >= 2) column |= (offset >> Vl86C110Constants.DramColumnHighShift) & Vl86C110Constants.DramColumnBitNine;
            if (size == 3) column |= (offset >> Vl86C110Constants.DramColumnBitThreeShift) & Vl86C110Constants.DramColumnBitThree;
        }
        return controller * _bytesPerController + (int)(((row & _dramRowMask) << (_dramColumnBits + Vl86C110Constants.DramCasBits)) |
            ((column & _dramColumnMask) << Vl86C110Constants.DramCasBits) | (offset & Vl86C110Constants.DramCasMask));
    }

    public uint ReadPhysicalWord(uint physical)
    {
        var index = RamIndex(physical & ~(uint)(Vl86C110Constants.WordBytes - 1));
        return index == Vl86C110Constants.Unmapped ? Vl86C110Constants.OpenBusWord : BinaryPrimitives.ReadUInt32LittleEndian(_ram.AsSpan(index, Vl86C110Constants.WordBytes));
    }

    public byte ReadPhysicalByte(uint physical)
    {
        var index = RamIndex(physical);
        return index == Vl86C110Constants.Unmapped ? Vl86C110Constants.OpenBusByte : _ram[index];
    }

    public void WritePhysicalWord(uint physical, uint value)
    {
        var index = RamIndex(physical & ~(uint)(Vl86C110Constants.WordBytes - 1));
        if (index != Vl86C110Constants.Unmapped) BinaryPrimitives.WriteUInt32LittleEndian(_ram.AsSpan(index, Vl86C110Constants.WordBytes), value);
    }

    public void WritePhysicalByte(uint physical, byte value)
    {
        var index = RamIndex(physical);
        if (index != Vl86C110Constants.Unmapped) _ram[index] = value;
    }

    public uint ReadRomWord(uint address) => BinaryPrimitives.ReadUInt32LittleEndian(
        _rom.Span.Slice((int)((address & Vl86C110Constants.RomOffsetMask & ~(uint)(Vl86C110Constants.WordBytes - 1)) % (uint)_rom.Length), Vl86C110Constants.WordBytes));

    public byte ReadRomByte(uint address) => _rom.Span[(int)((address & Vl86C110Constants.RomOffsetMask) % (uint)_rom.Length)];

    public int RomCycles(uint address, bool sequential)
    {
        var shift = address >= Vl86C110Constants.HighRomBase || BootRomMapped ? Vl86C110Constants.RomHighTimingShift : Vl86C110Constants.RomLowTimingShift;
        return ((Control >> shift) & Vl86C110Constants.RomTimingMask) switch
        {
            0 => Vl86C110Constants.RomTiming450Ns,
            1 => Vl86C110Constants.RomTiming325Ns,
            2 => Vl86C110Constants.RomTiming200Ns,
            _ => sequential ? Vl86C110Constants.RomTimingNibble : Vl86C110Constants.RomTiming200Ns
        };
    }

    public void WriteCam(uint address)
    {
        var controller = (int)((address >> Vl86C110Constants.CamControllerLowShift) & 1);
        if (PageShift != Vl86C110Constants.MinimumPageShift) controller |= (int)((address >> Vl86C110Constants.CamControllerHighShift) & 1) << 1;
        if (controller >= _controllerCount) return;
        var slot = controller * Vl86C110Constants.PhysicalPagesPerController + (int)(address & Vl86C110Constants.CamPhysicalMask);
        if (_camValid[slot] && _logicalSlots[_camLogical[slot]] == slot) _logicalSlots[_camLogical[slot]] = Vl86C110Constants.Unmapped;
        _camWords[slot] = address;
        _camValid[slot] = true;
        DecodeCam(slot);
    }

    private void DecodeCam(int slot)
    {
        var word = _camWords[slot];
        var size = PageShift - Vl86C110Constants.MinimumPageShift;
        var page = (word & Vl86C110Constants.CamPhysicalMask) >> size;
        if (size == 1) page |= (word & 1) << 6;
        else if (size == 2) page |= (word & 3) << 5;
        else if (size == 3) page |= ((word & 1) << 4) | ((word & 2) << 5) | ((word & 4) << 3);
        var high = ((word >> Vl86C110Constants.CamLogicalHighShift) & Vl86C110Constants.CamLogicalHighMask) << (11 - size);
        var logical = (int)(((word >> PageShift) & ((1u << (11 - size)) - 1)) | high);
        _camLogical[slot] = logical;
        _camPhysical[slot] = (uint)(slot / Vl86C110Constants.PhysicalPagesPerController * Vl86C110Constants.ControllerBytes) + (page << PageShift);
        _logicalSlots[logical] = slot;
    }

    private void RebuildCam()
    {
        RefreshRamAddressing();

        Array.Fill(_logicalSlots, Vl86C110Constants.Unmapped);

        for (var slot = 0; slot < _camValid.Length; slot++)
        {
            if (_camValid[slot])
                DecodeCam(slot);
        }
    }

    public void WriteRegister(uint address)
    {
        var dma = ((address >> Vl86C110Constants.DmaInputShift) & Vl86C110Constants.DmaInputMask) << Vl86C110Constants.DmaAddressShift;
        switch ((address >> Vl86C110Constants.RegisterShift) & Vl86C110Constants.RegisterMask)
        {
            case Vl86C110Constants.VideoInitRegister: _videoInit = dma; break;
            case Vl86C110Constants.VideoStartRegister: _videoStart = dma; break;
            case Vl86C110Constants.VideoEndRegister: _videoEnd = dma; break;
            case Vl86C110Constants.CursorInitRegister: _cursorInit = dma; CursorEnabled = true; break;
            case Vl86C110Constants.SoundStartRegister:
                _soundStart = dma;
                _soundStartWritten = true;
                _soundNextValid = _soundEndWritten;
                SetSoundInterrupt(false);
                break;
            case Vl86C110Constants.SoundEndRegister:
                _soundEnd = dma;
                _soundEndWritten = true;
                _soundNextValid = _soundStartWritten;
                break;
            case Vl86C110Constants.SoundPointerRegister:
                SwitchSoundBuffer();
                break;
            case Vl86C110Constants.ControlRegister:
                var previousShift = PageShift;
                Control = address & Vl86C110Constants.ControlMask;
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
        _videoPointer = (_videoPointer + Vl86C110Constants.DmaBurstBytes) & Vl86C110Constants.DmaAddressMask;
        if (_videoPointer > _videoEnd) _videoPointer = _videoStart;
    }

    public void ReadCursorBurst(Span<uint> words)
    {
        ReadDmaBurst(_cursorPointer, words);
        _cursorPointer = (_cursorPointer + Vl86C110Constants.DmaBurstBytes) & Vl86C110Constants.DmaAddressMask;
    }

    public void ReadSoundBurst(Span<uint> words)
    {
        ReadDmaBurst(_soundPointer, words);
        _soundPointer = (_soundPointer + Vl86C110Constants.DmaBurstBytes) & Vl86C110Constants.DmaAddressMask;
        if (_soundPointer <= _soundCurrentEnd) return;
        if (_soundNextValid) SwitchSoundBuffer();
        else { _soundPointer = _soundCurrentStart; SetSoundInterrupt(true); }
    }

    private void ReadDmaBurst(uint pointer, Span<uint> words)
    {
        if (words.Length != Vl86C110Constants.DmaBurstBytes / Vl86C110Constants.WordBytes) throw new ArgumentException(nameof(words));
        for (var index = 0; index < words.Length; index++) words[index] = ReadPhysicalWord(pointer + (uint)(index * Vl86C110Constants.WordBytes));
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
