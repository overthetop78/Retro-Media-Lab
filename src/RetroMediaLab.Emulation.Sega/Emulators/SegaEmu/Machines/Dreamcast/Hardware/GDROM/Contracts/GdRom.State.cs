using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
internal sealed unsafe partial class GdRom
{
    private readonly short[] CddaSector = new short[CddaSize];
    private uint _cddaIndex = CddaSize;
    private int _schedulerId = -1;
    internal int SenseAsc;
    internal int SenseAscq;
    internal int SenseKey;
    private byte _deviceControl;
    private bool _commandInterruptPending;
    private bool _openRequested;
    private int _scanStep;
    private uint _setModeOffset;
    private ReadParameters _readParameters;
    private PacketCommand _packet;
    private readonly DmaBuffer Dma;
    private readonly PioBuffer Pio = new();
    private byte _ataCommand;
    private Cdda _cdda;
    private DriveState _state;
    private GdRomDiscType _discType;
    private uint _dataWriteMode;
    private uint _driveSelect;
    private ErrorRegister _error;
    private InterruptReasonRegister _interruptReason;
    private FeaturesRegister _features;
    private SectorCountRegister _sectorCount;
    private SectorNumberRegister _sectorNumber;
    private StatusRegister _status;
    private ByteCountRegister _byteCount;
    private DriveHardwareInfo _hardware;
    [StructLayout(LayoutKind.Explicit, Size = 4)]
    private struct StatusRegister
    {
        [FieldOffset(0)]
        internal uint Raw;
        [FieldOffset(0)]
        internal byte Full;
        internal uint Check { readonly get => ((uint)Full >> 0) & 1u; set => Full = (byte)((Full & ~(1u << 0)) | ((value & 1u) << 0)); }
        internal uint Corr { readonly get => ((uint)Full >> 2) & 1u; set => Full = (byte)((Full & ~(1u << 2)) | ((value & 1u) << 2)); }
        internal uint Drq { readonly get => ((uint)Full >> 3) & 1u; set => Full = (byte)((Full & ~(1u << 3)) | ((value & 1u) << 3)); }
        internal uint Dsc { readonly get => ((uint)Full >> 4) & 1u; set => Full = (byte)((Full & ~(1u << 4)) | ((value & 1u) << 4)); }
        internal uint Df { readonly get => ((uint)Full >> 5) & 1u; set => Full = (byte)((Full & ~(1u << 5)) | ((value & 1u) << 5)); }
        internal uint Drdy { readonly get => ((uint)Full >> 6) & 1u; set => Full = (byte)((Full & ~(1u << 6)) | ((value & 1u) << 6)); }
        internal uint Bsy { readonly get => ((uint)Full >> 7) & 1u; set => Full = (byte)((Full & ~(1u << 7)) | ((value & 1u) << 7)); }
    }

    [StructLayout(LayoutKind.Explicit, Size = 4)]
    private struct ErrorRegister
    {
        [FieldOffset(0)]
        internal uint Raw;
        [FieldOffset(0)]
        internal byte Full;
        internal uint Ili { readonly get => ((uint)Full >> 0) & 1u; set => Full = (byte)((Full & ~(1u << 0)) | ((value & 1u) << 0)); }
        internal uint Eom { readonly get => ((uint)Full >> 1) & 1u; set => Full = (byte)((Full & ~(1u << 1)) | ((value & 1u) << 1)); }
        internal uint Abrt { readonly get => ((uint)Full >> 2) & 1u; set => Full = (byte)((Full & ~(1u << 2)) | ((value & 1u) << 2)); }
        internal uint Mcr { readonly get => ((uint)Full >> 3) & 1u; set => Full = (byte)((Full & ~(1u << 3)) | ((value & 1u) << 3)); }
        internal uint Sense { readonly get => ((uint)Full >> 4) & 15u; set => Full = (byte)((Full & ~(15u << 4)) | ((value & 15u) << 4)); }
    }

    [StructLayout(LayoutKind.Explicit, Size = 4)]
    private struct FeaturesRegister
    {
        [FieldOffset(0)]
        internal uint Raw;
        [FieldOffset(0)]
        internal byte Full;
        internal uint Dma { readonly get => ((uint)Full >> 0) & 1u; set => Full = (byte)((Full & ~(1u << 0)) | ((value & 1u) << 0)); }
        internal uint FeatureNumber { readonly get => ((uint)Full >> 0) & 127u; set => Full = (byte)((Full & ~(127u << 0)) | ((value & 127u) << 0)); }
        internal uint Value { readonly get => ((uint)Full >> 7) & 1u; set => Full = (byte)((Full & ~(1u << 7)) | ((value & 1u) << 7)); }
    }

    [StructLayout(LayoutKind.Explicit, Size = 4)]
    private struct InterruptReasonRegister
    {
        [FieldOffset(0)]
        internal uint Raw;
        [FieldOffset(0)]
        internal byte Full;
        internal uint CoD { readonly get => ((uint)Full >> 0) & 1u; set => Full = (byte)((Full & ~(1u << 0)) | ((value & 1u) << 0)); }
        internal uint Io { readonly get => ((uint)Full >> 1) & 1u; set => Full = (byte)((Full & ~(1u << 1)) | ((value & 1u) << 1)); }
    }

    [StructLayout(LayoutKind.Explicit, Size = 4)]
    private struct SectorCountRegister
    {
        [FieldOffset(0)]
        internal uint Raw;
        [FieldOffset(0)]
        internal byte Full;
        internal uint ModeVal { readonly get => ((uint)Full >> 0) & 15u; set => Full = (byte)((Full & ~(15u << 0)) | ((value & 15u) << 0)); }
        internal uint TransMode { readonly get => ((uint)Full >> 4) & 15u; set => Full = (byte)((Full & ~(15u << 4)) | ((value & 15u) << 4)); }
    }

    [StructLayout(LayoutKind.Explicit, Size = 4)]
    internal struct SectorNumberRegister
    {
        [FieldOffset(0)]
        internal uint Raw;
        [FieldOffset(0)]
        internal byte Full;
        internal uint Status { readonly get => ((uint)Full >> 0) & 15u; set => Full = (byte)((Full & ~(15u << 0)) | ((value & 15u) << 0)); }
        internal uint DiscFormat { readonly get => ((uint)Full >> 4) & 15u; set => Full = (byte)((Full & ~(15u << 4)) | ((value & 15u) << 4)); }
    }

    [StructLayout(LayoutKind.Explicit, Size = 2)]
    private struct ByteCountRegister
    {
        [FieldOffset(0)]
        internal byte Low;
        [FieldOffset(1)]
        internal byte High;
        [FieldOffset(0)]
        internal ushort Full;
    }

    internal ref Cdda HleCdda => ref _cdda;
    internal ref SectorNumberRegister HleSectorNumber => ref _sectorNumber;
    internal ref DriveHardwareInfo HleHardware => ref _hardware;
}
