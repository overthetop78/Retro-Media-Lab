using Eeprom128TimingConstants = RetroMediaLab.Chips.Memory.Generic.I2C.EEPROM128.Constants.Eeprom128TimingConstants;
using RetroMediaLab.Chips.Memory.Generic.I2C.EEPROM128.Interfaces;
namespace RetroMediaLab.Chips.Memory.Generic.I2C.EEPROM128.Services;

public sealed partial class Eeprom128
{
    private sealed class ContextState
    {
        public required int Version { get; init; }
        public required long WriteCycleClocks { get; init; }
        public required byte[] WriteAddresses { get; init; }
        public required byte[] WriteValues { get; init; }
        public required int WriteCount { get; init; }
        public required long ReferenceFrequency { get; init; }
        public required long ClockCount { get; init; }
        public required long? NextClockEvent { get; init; }
        public required byte DeviceAddress { get; init; }
        public required byte[] Bytes { get; init; }
        public required Phase Phase { get; init; }
        public required bool Clock { get; init; }
        public required bool Data { get; init; }
        public required bool Output { get; init; }
        public required bool Device { get; init; }
        public required bool Pointer { get; init; }
        public required bool Read { get; init; }
        public required bool AckSeen { get; init; }
        public required bool Accepted { get; init; }
        public required int Bits { get; init; }
        public required byte Shift { get; init; }
        public required byte Address { get; init; }
    }
}
