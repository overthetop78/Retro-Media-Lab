using System.Buffers.Binary;
using System.IO;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Interfaces;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Constants.Sf7000PortConstants;
using RetroMediaLab.Chips.IO.Intel.MCS80.Chip8255.Services;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Services.Ports;

internal sealed class Sf7000PeripheralPorts
{

    private readonly Ppi8255 _ppi = new();
    private readonly ISf7000Usart? _serial;
    private bool _strobeHigh = true;
    private bool _strobeDriven;
    private bool _settingPpiMode;
    private byte _printerData;
    private byte _printerDataDrive;

    internal Sf7000PeripheralPorts(ISf7000Usart? serial, Func<byte> readBoardPins, Action<byte, byte> writeBoardPins)
    {
        _serial = serial;
        _ppi.ReadPortA = () => (byte)((readBoardPins() & ~PrinterBusy) | (Printer?.Busy == false ? 0 : PrinterBusy));
        _ppi.PortBDriveChanged = (value, mask) =>
        {
            _printerData = value;
            _printerDataDrive = mask;
        };
        _ppi.PortCDriveChanged = (value, mask) =>
        {
            writeBoardPins((byte)(value & ~PrinterStrobe), (byte)(mask & ~PrinterStrobe));
            bool driven = (mask & PrinterStrobe) != 0;
            bool high = (value & PrinterStrobe) != 0;
            bool send = _strobeDriven && driven && _strobeHigh && !high && _printerDataDrive == byte.MaxValue;
            _strobeHigh = high;
            _strobeDriven = driven;
            if (send && !_settingPpiMode && Printer is { Busy: false } printer)
                printer.WriteByte(_printerData);
        };
    }

    internal ISf7000ParallelPrinter? Printer { get; set; }

    internal void ConnectSerial(ISf7000SerialDevice? device) => _serial?.Connect(device);

    internal void Reset() => _ppi.Reset();

    internal bool TryRead(uint port, out byte value)
    {
        int address = (byte)port;
        switch (address)
        {
            case >= 0xE4 and <= 0xE7:
                value = _ppi.Read(address - 0xE4);
                return true;
            case 0xE8 or 0xE9:
                value = _serial?.Read(control: address == 0xE9) ?? byte.MaxValue;
                return true;
            default:
                value = byte.MaxValue;
                return false;
        }
    }

    internal bool TryWrite(uint port, byte value)
    {
        int address = (byte)port;
        switch (address)
        {
            case >= 0xE4 and <= 0xE7:
                _settingPpiMode = address == 0xE7 && (value & 0x80) != 0;
                try { _ppi.Write(address - 0xE4, value); }
                finally { _settingPpiMode = false; }
                return true;
            case 0xE8 or 0xE9:
                _serial?.Write(control: address == 0xE9, value);
                return true;
            default:
                return false;
        }
    }
    internal int ContextSize => 4 + _ppi.ContextSize + 5;

    internal void SaveContext(Span<byte> state)
    {
        if (state.Length < ContextSize) throw new ArgumentException("Short SF-7000 port context.", nameof(state));
        BinaryPrimitives.WriteUInt32LittleEndian(state, 0x53504601);
        _ppi.SaveContext(state.Slice(4, _ppi.ContextSize));
        int offset = 4 + _ppi.ContextSize;
        state[offset++] = _strobeHigh ? (byte)1 : (byte)0;
        state[offset++] = _strobeDriven ? (byte)1 : (byte)0;
        state[offset++] = _settingPpiMode ? (byte)1 : (byte)0;
        state[offset++] = _printerData;
        state[offset] = _printerDataDrive;
    }

    internal bool CanLoadContext(ReadOnlySpan<byte> state)
    {
        if (state.Length != ContextSize || BinaryPrimitives.ReadUInt32LittleEndian(state) != 0x53504601 ||
            !_ppi.CanLoadContext(state.Slice(4, _ppi.ContextSize))) return false;
        int offset = 4 + _ppi.ContextSize;
        return state[offset] <= 1 && state[offset + 1] <= 1 && state[offset + 2] <= 1;
    }

    internal void LoadContext(ReadOnlySpan<byte> state)
    {
        if (!CanLoadContext(state)) throw new InvalidDataException("Invalid SF-7000 port context.");
        _ppi.LoadContext(state.Slice(4, _ppi.ContextSize));
        int offset = 4 + _ppi.ContextSize;
        _strobeHigh = state[offset++] != 0;
        _strobeDriven = state[offset++] != 0;
        _settingPpiMode = state[offset++] != 0;
        _printerData = state[offset++];
        _printerDataDrive = state[offset];
    }

}
