using Master = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMaster.Common.Constants.MasterConstants;
using Plus = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.ModelBPlus.Constants.ModelBPlusConstants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;
using SidewaysExpansionConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.SidewaysExpansionConstants;
using DiskConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Constants.DiskConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.BbcMicro.Common.Services;

/// <summary>Banques ROM latérales et verrou ROMSEL : des données externes, aucune ROM intégrée au code.</summary>
internal sealed partial class SidewaysRoms
{
    private readonly byte[]?[] _banks = new byte[DiskConstants.RomBankCount][];
    private readonly bool[] _writable = new bool[DiskConstants.RomBankCount];
    private readonly bool[] _protected = new bool[DiskConstants.RomBankCount];
    private readonly int _basicBank;
    private readonly bool _modelBPlus;
    private readonly bool _broadcastToBankZero;
    private int _selected;
    internal SidewaysRoms(ReadOnlySpan<byte> basic, IReadOnlyDictionary<int, byte[]>? additional = null, SidewaysExpansionSettings? expansion = null, int modelBPlusMemory = 0, bool master = false, int masterBasicBank = Master.BasicBank)
    {
        if (basic.Length != DiskConstants.RomBankSize) throw new ArgumentException(nameof(basic));
        expansion ??= new();
        if (expansion.Modules is < 0 or > SidewaysExpansionConstants.SocketCount || expansion.AriesB12 && !SidewaysExpansionConstants.AriesModels.Values.Contains(expansion.AriesRamBytes)) throw new ArgumentOutOfRangeException(nameof(expansion));
        _basicBank = master ? masterBasicBank : expansion.MapNativeBank(DiskConstants.BasicBank);
        _selected = _basicBank;
        _broadcastToBankZero = expansion.AriesB12;
        _banks[_basicBank] = basic.ToArray();
        _modelBPlus = modelBPlusMemory != 0;
        if (_modelBPlus) _banks[_basicBank - 1] = _banks[_basicBank];
        foreach (var bank in additional ?? new Dictionary<int, byte[]>())
        {
            if (bank.Key < 0 || bank.Key >= DiskConstants.RomBankCount || bank.Key == _basicBank || bank.Value.Length != DiskConstants.RomBankSize) throw new ArgumentException(nameof(additional));
            _banks[bank.Key] = bank.Value.ToArray();
        }
        if (modelBPlusMemory == Plus.ExpandedBytes || master)
            foreach (var bank in master ? Master.RamBanks : Plus.RamBanks)
            {
                if (_banks[bank] is not null) throw new ArgumentException(nameof(additional));
                _banks[bank] = new byte[DiskConstants.RomBankSize];
                _writable[bank] = true;
            }
        for (var bank = 0; bank < DiskConstants.RomBankCount; bank++)
        {
            if (!expansion.IsRamBank(bank)) continue;
            if (_banks[bank] is not null) throw new ArgumentException(nameof(additional));
            _banks[bank] = new byte[expansion.RamBankBytes(bank)];
            _writable[bank] = true;
        }
    }
    internal void Select(byte value)
    {
        _selected = value & (DiskConstants.RomBankCount - 1);
        if (_modelBPlus || _broadcastToBankZero || !_writable[_selected]) return;
        if ((value & SidewaysExpansionConstants.ProtectCommandMask) == SidewaysExpansionConstants.ProtectCommand) _protected[_selected] = true;
        else if ((value & SidewaysExpansionConstants.ProtectCommandMask) == SidewaysExpansionConstants.UnprotectCommand) _protected[_selected] = false;
    }

    /// <summary>Seules les banques RAM présentes et non protégées acceptent l'écriture.</summary>
    internal void Write(ushort address, byte value)
    {
        var target = _broadcastToBankZero ? 0 : _selected;
        var offset = address & (DiskConstants.RomBankSize - 1);
        if (_writable[target] && !_protected[target] && offset < _banks[target]!.Length) _banks[target]![offset] = value;
    }
    internal byte Read(ushort address) => _banks[_selected] is { } data && (address & (DiskConstants.RomBankSize - 1)) < data.Length ? data[address & (DiskConstants.RomBankSize - 1)] : (byte)255;
    internal void Reset()
    {
        _selected = _basicBank;
        Array.Clear(_protected);
        for (var bank = 0; bank < DiskConstants.RomBankCount; bank++)
            if (_writable[bank]) Array.Clear(_banks[bank]!);
    }
}
