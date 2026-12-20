namespace RetroMediaLab.Chips.Memory.Generic.I2C.EEPROM128.Interfaces;
/// <summary>Lignes I²C et opérations publiques de l’EEPROM série de 128 octets.</summary>
public interface IEeprom128
{
    bool ClockHigh { get; }
    bool DataHigh { get; }
    long ReferenceFrequency { get; }
    long ClockCount { get; }
    long? NextClockEvent { get; }
    bool Writing { get; }
    event Action<long?>? NextClockEventChanged;
    void AdvanceTo(long clock);

    void SetLines(bool clock, bool data);
    byte[] Export();
    void Import(ReadOnlySpan<byte> bytes);
}
