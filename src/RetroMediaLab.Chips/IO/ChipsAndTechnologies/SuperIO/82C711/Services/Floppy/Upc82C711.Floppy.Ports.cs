using RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Contracts;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Services;

public sealed partial class Upc82C711
{
    public bool FloppyActive => Floppy.Active;
    public bool FloppyReading => Floppy.Reading;
    public bool FloppyWriting => Floppy.Writing;
    public bool FloppyIrq => Floppy.Irq;
    public bool FloppyDrq => Floppy.Drq;
    public int FloppyHead => Floppy.Head;
    public bool FloppyHeadLoaded => Floppy.HeadLoaded;
    public bool FloppyMfm => Floppy.Mfm;
    public bool FloppyWriteEnable => Floppy.WriteEnable;
    public ulong FloppyWriteSignalHalfClocks => Floppy.WriteSignalHalfClocks;
    public int FloppyDataRate => (int)Floppy.DataRate;
    public byte? FloppyBusData => Floppy.BusData;
    public UpcFloppyPrecompensation FloppyPrecompensation => (UpcFloppyPrecompensation)Floppy.Precompensation;

    public Action<ulong, bool>? FloppyWriteEnableChanged
    {
        get => Floppy.WriteEnableChanged;
        set => Floppy.WriteEnableChanged = value;
    }

    public Action<ulong, bool>? FloppyWriteDataChanged
    {
        get => Floppy.WriteDataChanged;
        set => Floppy.WriteDataChanged = value;
    }

    public long FloppyReadBytes(int unit) => Floppy.ReadBytes(unit);
    public long FloppyWrittenBytes(int unit) => Floppy.WrittenBytes(unit);
    public void FloppySetIndex(bool high) => Floppy.SetIndex(high);
    public void FloppySetReadSignals(bool window, bool readData) => Floppy.SetReadSignals(window, readData);
    public void FloppySetWriteClock(bool high) => Floppy.SetWriteClock(high);
}
