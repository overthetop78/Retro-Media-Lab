using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Enums;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Interfaces;

/// <summary>Contrat matériel du composant FloppyController ; aucune ressource hôte n'est possédée par ce contrat.</summary>
internal interface IFloppyController
{
    Action<bool>? InterruptChanged { get; set; }

    Action<bool>? DataRequestChanged { get; set; }

    bool Irq { get; }

    bool Drq { get; }

    int Unit { get; }
    int Head { get; }
    bool Mfm { get; }
    bool Sync { get; }
    bool LowCurrent { get; }
    Action? DriveSignalsChanged { get; set; }
    bool SeekMode { get; }
    bool Step { get; }
    bool Direction { get; }
    bool FaultResetStep { get; }
    bool LowCurrentDirection { get; }
    bool FaultReset { get; }
    Action<bool>? FaultResetChanged { get; set; }
    bool HeadLoaded { get; }
    bool WriteEnable { get; }
    bool WriteData { get; }
    ulong WriteSignalHalfClocks { get; }
    FloppyControllerPrecompensation Precompensation { get; }
    bool Preshift0 { get; }
    bool Preshift1 { get; }
    Action<ulong, FloppyControllerPrecompensation>? PrecompensationChanged { get; set; }
    Action<ulong, bool>? WriteDataChanged { get; set; }
    Action<ulong, bool>? WriteEnableChanged { get; set; }
    void SetIndex(bool high);
    void SetReadSignals(bool window, bool readData);
    void SetWriteClock(bool high);

    long NextEventTicks { get; }

    bool Active { get; }

    bool Writing { get; }

    bool Reading { get; }

    long ReadBytes(int unit);
    long WrittenBytes(int unit);
    long ByteTicks { get; }

    FloppyControllerDataRate DataRate { get; set; }
    FloppyControllerPowerState PowerState { get; }
    void WriteAuxiliaryCommand(byte value);

    byte? BusData { get; }

    void SetBus(bool selected, bool read, bool write, bool dataRegister,
        bool dmaAcknowledge = false, byte value = FloppyConstants.OpenBus);
    void SetReset(bool asserted);
    int ContextSize { get; }
    void SaveContext(Span<byte> destination);
    byte[] SaveContext();
    bool CanLoadContext(ReadOnlySpan<byte> context);
    void LoadContext(ReadOnlySpan<byte> context);
    void Reset();
    byte ReadMainStatus();
    byte ReadFifo();
    void WriteFifo(byte value);
    byte ReadDma();
    void WriteDma(byte value);
    void SetTerminalCount(bool high);
    void Advance(int ticks);
}
