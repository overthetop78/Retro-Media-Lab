using RetroMediaLab.Chips.Timers.Hitachi.HD1468xx.HD146818.Contracts;
namespace RetroMediaLab.Chips.Timers.Hitachi.HD1468xx.HD146818.Contracts;

public sealed record Hd146818State
{
    public required int Version { get; init; }
    public required long ReferenceFrequency { get; init; }
    public required int ClockFrequency { get; init; }
    public required Hd146818Variant Variant { get; init; }
    public required byte[] Registers { get; init; }
    public required bool Reset { get; init; }
    public required bool PowerSense { get; init; }
    public required bool Irq { get; init; }
    public required bool SquareWave { get; init; }
    public required bool ClockOut { get; init; }
    public required bool ClockFrequencySelect { get; init; }
    public required bool UpdateInProgress { get; init; }
    public required long NextUip { get; init; }
    public required long UpdateEnd { get; init; }
    public required long HalfClocks { get; init; }
    public required long DividerOrigin { get; init; }
    public required long ReferenceClock { get; init; }
    public required int BusAddress { get; init; }
    public required bool BusAddressStrobe { get; init; }
    public required bool BusDataStrobe { get; init; }
    public required bool BusIntelMode { get; init; }
    public required bool BusReading { get; init; }
    public required bool BusWriting { get; init; }
    public required bool Standby { get; init; }
    public required bool StandbyPin { get; init; }
    public required bool StandbySample { get; init; }
    public required bool MotorolaMode { get; init; }
    public required byte BusReadData { get; init; }
    public required int? InitialMonthLength { get; init; }
    public required bool AutumnAdjustmentDone { get; init; }
}
