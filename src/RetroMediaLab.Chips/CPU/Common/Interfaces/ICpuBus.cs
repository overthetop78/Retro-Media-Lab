using RetroMediaLab.Chips.CPU.Common.Contracts;

namespace RetroMediaLab.Chips.CPU.Common.Interfaces;

/// <summary>Broches vues par le 6502 ; le CPU ignore le modèle de machine et le SDK de l'application.</summary>
/// <remarks>Chaque transfert de lecture/écriture suit Tick. Si le bus implémente ICpuBusCyclePins,
/// le CPU lui présente préalablement l'adresse et le sens. Le bus appartient à la machine.</remarks>
public interface ICpuBus
{
    /// <summary>Raccordement fixe des broches auxiliaires. All préserve les bus existants et les bancs de signaux.</summary>
    CpuBusControlSignals ControlSignals => CpuBusControlSignals.All;
    byte Read(ushort address);
    /// <summary>Lit le code visible sans transfert, tick ni effet d'E/S. False si le bus ne fournit pas cette capacité.</summary>
    bool TryReadCode(ushort address, out byte value) { value = 0; return false; }
    /// <summary>Autorise le report des ticks d'une instruction de lecture entière.
    /// Les ticks ne modifient pas les pages directes et n'observent pas les registres CPU.
    /// La capacité et les pages restent stables jusqu'à la libération du CPU.</summary>
    bool SupportsDeferredReadCycles => false;
    /// <summary>Page de 256 octets sans effet de lecture, empruntée par le CPU.
    /// Le propriétaire conserve le stockage ; le CPU libère uniquement son épinglage.</summary>
    bool TryGetDirectReadPage(ushort address, out ReadOnlyMemory<byte> bytes, out ushort physicalAddress)
    { bytes = default; physicalAddress = 0; return false; }
    /// <summary>Termine le cycle d'une lecture directe après Tick et l'échantillonnage des interruptions.</summary>
    void CompleteDirectReadCycle() { }
    /// <summary>Niveau des données lorsque les sorties d'adresse et R/W du CPU sont libérées par BE.</summary>
    byte ReadFloatingData() => byte.MaxValue;
    void Write(ushort address, byte value);
    void Tick();
    bool Irq { get; }
    bool Nmi { get; }
    /// <summary>RDY haut : la lecture peut se terminer. Les écritures NMOS continuent même quand RDY est bas.</summary>
    bool Ready => true;
    /// <summary>RESET actif logiquement : inhibe les transferts jusqu'à sa libération.</summary>
    bool ResetRequested => false;
    /// <summary>DBE haut pendant le transfert : le 6502 peut piloter ses sorties de données.</summary>
    bool DataBusEnabled => true;
    /// <summary>Cycle d'écriture dont les données CPU sont en haute impédance ; le bus détermine sa réponse électrique.</summary>
    void WriteUndriven(ushort address) { }
    /// <summary>SO actif : un front inactif vers actif positionne V sur le 6502.</summary>
    bool SetOverflow => false;
    /// <summary>SYNC est actif pendant la lecture d'un opcode, y compris une lecture abandonnée pour interruption.</summary>
    void SetSync(bool asserted) { }
}
