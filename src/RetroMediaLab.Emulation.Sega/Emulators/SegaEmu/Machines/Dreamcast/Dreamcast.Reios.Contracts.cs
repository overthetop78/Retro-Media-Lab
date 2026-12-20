using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;
using System.IO;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Memory.Flash;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static unsafe partial class DreamcastReios
{
    internal static partial void Init();
    internal static partial void Serialize(BinaryWriter writer);
    internal static partial void Deserialize(BinaryReader reader, int version);
    internal static partial void Term();
    internal static partial void SetFlash(DreamcastFirmwareFlash flash);
    internal static partial void Reset(Span<byte> rom);
    internal static partial void Trap(Sh4FirmwareTrapContext context, uint opcode);
    internal static partial void DiskId();

    internal sealed class IpMeta
    {
        internal const int Size = 256;
        private readonly byte[] _data = new byte[Size];

        internal Span<byte> Data => _data;
        internal ReadOnlySpan<byte> HardwareId => _data.AsSpan(0, 16);
        internal ReadOnlySpan<byte> MakerId => _data.AsSpan(16, 16);
        internal ReadOnlySpan<byte> Ks => _data.AsSpan(32, 5);
        internal ReadOnlySpan<byte> DiscType => _data.AsSpan(37, 6);
        internal ReadOnlySpan<byte> DiscNumber => _data.AsSpan(43, 5);
        internal ReadOnlySpan<byte> AreaSymbols => _data.AsSpan(48, 8);
        internal ReadOnlySpan<byte> Control => _data.AsSpan(56, 4);
        internal byte Dev => _data[60];
        internal byte Vga => _data[61];
        internal byte WinCe => _data[62];
        internal byte Unknown1 => _data[63];
        internal ReadOnlySpan<byte> ProductNumber => _data.AsSpan(64, 10);
        internal ReadOnlySpan<byte> ProductVersion => _data.AsSpan(74, 6);
        internal ReadOnlySpan<byte> ReleaseDate => _data.AsSpan(80, 8);
        internal ReadOnlySpan<byte> Unknown2 => _data.AsSpan(88, 8);
        internal ReadOnlySpan<byte> BootFileName => _data.AsSpan(96, 16);
        internal ReadOnlySpan<byte> SoftwareCompany => _data.AsSpan(112, 16);
        internal ReadOnlySpan<byte> SoftwareName => _data.AsSpan(128, 128);

        internal bool IsWindowsCe() => WinCe == (byte)'1' || BootFileName[..12].SequenceEqual("0WINCEOS.BIN"u8);
        internal bool SupportsVga() => Vga == (byte)'1';
        internal bool IsGdRom() => DiscType.SequenceEqual("GD-ROM"u8);
        internal bool IsMilCd() => DiscType.SequenceEqual("MIL CD"u8);
    }

    internal const ushort Opcode = 0x085b;
}
