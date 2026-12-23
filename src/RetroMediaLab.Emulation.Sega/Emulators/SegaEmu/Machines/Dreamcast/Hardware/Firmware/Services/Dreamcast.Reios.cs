using System.Buffers.Binary;
using System.Diagnostics;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed unsafe partial class DreamcastReios
{
    private readonly DreamcastEmulator _owner;
    internal DreamcastReios(DreamcastEmulator owner)
    {
        _owner = owner;
        _hooks = new Dictionary<uint, Action>
        {
        [SyscallAddress(0xa0000000)] = Boot,
        [SyscallAddress(0x8c001000)] = SysSystem,
        [SyscallAddress(0x8c001002)] = SysFont,
        [SyscallAddress(0x8c001004)] = SysFlashRom,
        [SyscallAddress(0x8c001006)] = _owner.GdRomHle.Op,
        [SyscallAddress(0x8c001008)] = SysMisc,
        [SyscallAddress(BiosEntryPointGd2)] = _owner.GdRomHle.Op,
        };
    }

    private DreamcastFirmwareFlash _flashRom;
    private uint _baseFad = 45150;
    private bool _descramble;
    private uint _bootSectors;
    private Sh4FirmwareContext Context => _owner.Sh4.FirmwareContext;

    private static uint SyscallAddress(uint address) => (address & 0x1fffffff) | 0x80000000;

    private readonly Dictionary<uint, Action> _hooks;

    internal void Trap(Sh4FirmwareTrapContext context, uint opcode)
    {
        Sh4Machine.Verify(opcode == Opcode);
        uint pc = context.ProgramCounter - 2;
        uint mapped = SyscallAddress(pc);
        if (!_hooks.TryGetValue(mapped, out Action? hook))
        {
            Debug.WriteLine($"{nameof(Trap)}: {mapped:x8} {pc:x8}");
            return;
        }

        hook();
        if (pc == context.ProgramCounter - 2)
            context.ProgramCounter = context.ProcedureRegister;
    }

    internal void SetFlash(DreamcastFirmwareFlash flash) => _flashRom = flash;

    internal bool WriteBroadbandIpv4(uint address, uint mask, uint broadcast, uint gateway) =>
        _flashRom.TryWriteBroadbandIpv4(address, mask, broadcast, gateway);

    internal bool WriteBroadbandDhcp() => _flashRom.TryWriteBroadbandDhcp();

    internal void Reset(Span<byte> rom)
    {
        int biosSize = (int)_owner.Sh4.Platform.BiosSize;
        rom[..biosSize].Clear();
        new Span<byte>(Context.AddressSpace.GetWritableMemoryPointer(0x8c000000, _owner.Sh4.Platform.RamSize),
            (int)_owner.Sh4.Platform.RamSize).Clear();

        BinaryPrimitives.WriteUInt16LittleEndian(rom, Opcode);
        BinaryPrimitives.WriteUInt32LittleEndian(rom[0x44c..], 0xe303d463);
        BinaryPrimitives.WriteUInt32LittleEndian(rom[0x1c..], 0x71294118);
        BinaryPrimitives.WriteUInt32LittleEndian(rom[0x8..], 0x44094409);


        _bootSectors = 0;
        _owner.GdRomHle.Reset();
    }

}
