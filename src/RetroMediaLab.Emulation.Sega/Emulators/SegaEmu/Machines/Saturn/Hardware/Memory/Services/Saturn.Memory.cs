using MemoryHandlers = RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts.Sh2MemoryHandlers;
using System.IO;
using RetroMediaLab.Chips.Audio.Yamaha.SCSP;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;
using RetroMediaLab.Chips.CPU.Hitachi.SH1;
using RetroMediaLab.Chips.CPU.Hitachi.SH2;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using static RetroMediaLab.Chips.Common.Memory.MemoryAccess;

using RetroMediaLab.Chips.Controllers.Sega;
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;

public sealed partial class SaturnMemory
{

    private readonly byte[] _biosRom = new byte[0x80000];
    private readonly byte[] _highWram = new byte[0x100000];
    private readonly byte[] _lowWram = new byte[0x100000];
    internal Span<byte> DmaHighWram => _highWram;
    internal Span<byte> DmaLowWram => _lowWram;
    private readonly byte[] _backupRam = new byte[0x10000];
    private readonly byte[] _sh1Rom = new byte[0x10000];
    private readonly byte[] _sh1Dram = new byte[0x80000];
    private readonly byte[] _sh1MpegRom = new byte[0x80000];

    internal ReadOnlySpan<byte> Sh1Rom => _sh1Rom;
    public Span<byte> Sh1Dram => _sh1Dram;
    internal ReadOnlySpan<byte> Sh1MpegRom => _sh1MpegRom;

    public bool BackupRamWritten { get; set; }

}
