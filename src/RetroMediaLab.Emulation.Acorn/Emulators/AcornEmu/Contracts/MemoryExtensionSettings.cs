using MemoryExtensionConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.MemoryExtensionConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Contracts;

/// <summary>Carte Shadow RAM choisie ; sa capacité reste distincte de la RAM principale.</summary>
internal sealed record MemoryExtensionSettings(string Card)
{
    /// <summary>Présence physique de la carte.</summary>
    internal bool Enabled => Card != MemoryExtensionConstants.None;
    /// <summary>Capacité physique de la carte sélectionnée, sans addition à la RAM principale.</summary>
    internal int Bytes => Card switch
    {
        MemoryExtensionConstants.None => 0,
        MemoryExtensionConstants.AriesB20 => MemoryExtensionConstants.AriesBytes,
        MemoryExtensionConstants.Watford32 => MemoryExtensionConstants.WatfordBytes,
        _ => throw new ArgumentOutOfRangeException(nameof(Card))
    };
    /// <summary>Nom invariant de la ROM de gestion attendue.</summary>
    internal string FirmwareName => Card switch
    {
        MemoryExtensionConstants.AriesB20 => MemoryExtensionConstants.AriesName,
        MemoryExtensionConstants.Watford32 => MemoryExtensionConstants.WatfordName,
        _ => throw new ArgumentOutOfRangeException(nameof(Card))
    };
}
