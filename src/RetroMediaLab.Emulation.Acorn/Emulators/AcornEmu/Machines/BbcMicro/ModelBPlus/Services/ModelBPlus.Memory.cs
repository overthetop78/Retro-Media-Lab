using ModelBPlusConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelBPlus.Constants.ModelBPlusConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelBPlus.Services;

/// <summary>PAL de sélection mémoire du B+ ; la RAM principale est empruntée à la carte.</summary>
internal sealed partial class ModelBPlusMemory
{
    private readonly byte[] _shadow = new byte[ModelBPlusConstants.ShadowBytes];
    private readonly byte[] _private = new byte[ModelBPlusConstants.PrivateBytes];
    private bool _paged;
    internal bool ShadowEnabled { get; private set; }
    internal bool Select(ushort address, byte value)
    {
        if (address < ModelBPlusConstants.ControlStart || address >= ModelBPlusConstants.ControlEnd) return false;
        switch (address & ModelBPlusConstants.ShadowRegister)
        {
            case ModelBPlusConstants.RomRegister: _paged = (value & ModelBPlusConstants.EnableBit) != 0; break;
            case ModelBPlusConstants.ShadowRegister: ShadowEnabled = (value & ModelBPlusConstants.EnableBit) != 0; break;
        }
        return true;
    }

    internal bool PrivateSelected(ushort address) => _paged && address >= ModelBPlusConstants.PrivateStart && address < ModelBPlusConstants.PrivateEnd;
    internal byte ReadPrivate(ushort address) => _private[address - ModelBPlusConstants.PrivateStart];
    internal void WritePrivate(ushort address, byte value) => _private[address - ModelBPlusConstants.PrivateStart] = value;
    internal bool UsesShadow(ushort address, ushort instruction) => ShadowEnabled && address >= ModelBPlusConstants.ShadowStart && address < ModelBPlusConstants.RamEnd
        && (instruction >= ModelBPlusConstants.MosDriverStart && instruction < ModelBPlusConstants.MosDriverEnd
            || _paged && instruction >= ModelBPlusConstants.PrivateDriverStart && instruction < ModelBPlusConstants.PrivateEnd);
    internal byte Read(ushort address, ushort instruction, byte[] main) => UsesShadow(address, instruction) ? _shadow[address - ModelBPlusConstants.ShadowStart] : main[address];
    internal void Write(ushort address, ushort instruction, byte value, byte[] main)
    {
        if (UsesShadow(address, instruction)) _shadow[address - ModelBPlusConstants.ShadowStart] = value;
        else main[address] = value;
    }
    internal byte ReadVideo(int address, byte[] main) => ShadowEnabled && address >= ModelBPlusConstants.ShadowStart
        ? _shadow[address - ModelBPlusConstants.ShadowStart] : main[address];
    internal void Reset(bool cold)
    {
        _paged = false;
        ShadowEnabled = false;
        if (!cold) return;
        Array.Clear(_shadow);
        Array.Clear(_private);
    }
}
