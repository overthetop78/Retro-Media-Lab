namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal interface ISegaInputBus
{
    uint MainCycles { get; }
    uint Z80Cycles { get; }

    byte Region { get; }
    byte VersionPins { get; }

    int ViewportWidth { get; }
    int ViewportHeight { get; }

    ushort VerticalCounter { get; }
    uint HvcLatch { get; set; }

    bool BootRomMapped { get; }

    ReadOnlyMemory<byte> VdpRegisters { get; }
    ReadOnlyMemory<byte> HorizontalCounterTable { get; }

    void SetPsgPanning(uint cycles, uint panning);
    void SwitchSmsCartridge(byte mode);
    void UpdateMainIrq(uint level);
}
