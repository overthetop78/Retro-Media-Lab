using SidewaysExpansionConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.SidewaysExpansionConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;

/// <summary>Montage physique sur les supports ROM, indépendant de la RAM principale et de la carte Shadow.</summary>
internal sealed record SidewaysExpansionSettings(int Modules = 0, bool RamRom = false, bool AriesB12 = false, int AriesRamBytes = 0)
{
    /// <summary>Nombre total d'octets RAM effectivement présents.</summary>
    internal int RamBytes => AriesB12 ? AriesRamBytes : RamRom ? Modules * SidewaysExpansionConstants.RamBytesPerModule : 0;
    /// <summary>Nombre de supports de puces ROM du montage.</summary>
    internal int RomSocketCount => AriesB12 ? SidewaysExpansionConstants.AriesRomSockets : Modules;
    /// <summary>Capacité RAM effectivement installée sur une banque.</summary>
    internal int RamBankBytes(int bank) => AriesB12 ? bank == 0 ? AriesRamBytes : 0
        : RamRom && bank >= 0 && bank < SidewaysExpansionConstants.RamBanksPerModule * SidewaysExpansionConstants.SocketCount && bank % SidewaysExpansionConstants.SocketCount < Modules ? SidewaysExpansionConstants.BankBytes : 0;
    /// <summary>Présence physique d'une banque RAM.</summary>
    internal bool IsRamBank(int bank) => RamBankBytes(bank) > 0;
    /// <summary>Présence d'un support ROM correspondant à la banque.</summary>
    internal bool IsChipBank(int bank) => AriesB12 ? bank is >= 1 and <= SidewaysExpansionConstants.AriesRomSockets
        : bank >= (RamRom ? SidewaysExpansionConstants.RamRomFirstRomBank : 0) && bank < SidewaysExpansionConstants.SocketCount * SidewaysExpansionConstants.SocketCount && bank % SidewaysExpansionConstants.SocketCount < Modules;
    /// <summary>Support physique contenant une banque ROM.</summary>
    internal int ChipSocket(int bank) => AriesB12 ? bank - 1 : bank % SidewaysExpansionConstants.SocketCount;
    /// <summary>Position d'une banque dans le contenu binaire de sa puce.</summary>
    internal int ChipGroup(int bank) => AriesB12 ? 0 : bank / SidewaysExpansionConstants.SocketCount - (RamRom ? SidewaysExpansionConstants.RamRomFirstRomBank / SidewaysExpansionConstants.SocketCount : 0);
    /// <summary>Réaffectation des ROM d'origine lorsque les quatre supports sont repris sur B12.</summary>
    internal int MapNativeBank(int bank) => AriesB12 && bank is >= SidewaysExpansionConstants.NativeFirstBank and < SidewaysExpansionConstants.NativeFirstBank + SidewaysExpansionConstants.SocketCount ? bank - SidewaysExpansionConstants.AriesNativeBankOffset : bank;
    /// <summary>Banques alimentées par une puce physique.</summary>
    internal IEnumerable<int> BanksForSocket(int socket)
    {
        if (AriesB12) { yield return socket + 1; yield break; }
        for (var bank = socket; bank < SidewaysExpansionConstants.SocketCount * SidewaysExpansionConstants.SocketCount; bank += SidewaysExpansionConstants.SocketCount)
            if (IsChipBank(bank)) yield return bank;
    }
}
