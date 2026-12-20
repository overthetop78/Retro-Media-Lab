using MasterConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Constants.MasterConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Services;

/// <summary>LYNNE (20 Kio), ANDY (4 Kio) et HAZEL (8 Kio) ; le MOS sélectionne les accès par ACCCON et ROMSEL.</summary>
internal sealed partial class MasterMemory
{
    private readonly byte[] _shadow = new byte[MasterConstants.ShadowBytes];
    private readonly byte[] _andy = new byte[MasterConstants.AndyBytes];
    private readonly byte[] _hazel = new byte[MasterConstants.HazelBytes];
    internal byte RomSelect { get; private set; }
    internal byte AccessControl { get; private set; }
    internal bool Irq => (AccessControl & MasterConstants.InterruptRequest) != 0;
    internal Action<bool>? IrqChanged { get; set; }
    internal bool TestRom(ushort address) => address is >= MasterConstants.IoStart and < MasterConstants.IoEnd && (AccessControl & MasterConstants.TestRom) != 0;
    internal void Select(ushort address, byte value)
    {
        if ((address & ~3) == MasterConstants.RomSelect) RomSelect = (byte)(value & MasterConstants.RomSelectMask);
        else if ((address & ~3) == MasterConstants.AccessControl)
        {
            var previous = Irq;
            AccessControl = value;
            if (previous != Irq) IrqChanged?.Invoke(Irq);
        }
    }
    private bool Shadow(ushort address, ushort instruction) => address is >= MasterConstants.ShadowStart and < MasterConstants.RamEnd
        && ((instruction is >= MasterConstants.HazelStart and < MasterConstants.HazelEnd && (AccessControl & MasterConstants.HazelSelected) == 0)
            ? (AccessControl & MasterConstants.MosShadow) != 0 : (AccessControl & MasterConstants.CpuShadow) != 0);
    internal bool Private(ushort address) => address is >= MasterConstants.RamEnd and < MasterConstants.AndyEnd && (RomSelect & MasterConstants.AndySelected) != 0
        || address is >= MasterConstants.HazelStart and < MasterConstants.HazelEnd && (AccessControl & MasterConstants.HazelSelected) != 0;
    internal byte Read(ushort address, ushort instruction, byte[] main) => Private(address)
        ? address < MasterConstants.AndyEnd ? _andy[address - MasterConstants.RamEnd] : _hazel[address - MasterConstants.HazelStart]
        : Shadow(address, instruction) ? _shadow[address - MasterConstants.ShadowStart] : main[address];
    internal void Write(ushort address, ushort instruction, byte value, byte[] main)
    {
        if (Private(address)) { if (address < MasterConstants.AndyEnd) _andy[address - MasterConstants.RamEnd] = value; else _hazel[address - MasterConstants.HazelStart] = value; }
        else if (Shadow(address, instruction)) _shadow[address - MasterConstants.ShadowStart] = value;
        else main[address] = value;
    }
    internal byte ReadVideo(int address, byte[] main) => address is >= MasterConstants.ShadowStart and < MasterConstants.RamEnd && (AccessControl & MasterConstants.DisplayShadow) != 0 ? _shadow[address - MasterConstants.ShadowStart] : main[address & (MasterConstants.MainBytes - 1)];
    internal void Reset(bool cold)
    {
        var previous = Irq;
        RomSelect = 0; AccessControl = 0;
        if (previous) IrqChanged?.Invoke(false);
        if (cold) { Array.Clear(_shadow); Array.Clear(_andy); Array.Clear(_hazel); }
    }
}
