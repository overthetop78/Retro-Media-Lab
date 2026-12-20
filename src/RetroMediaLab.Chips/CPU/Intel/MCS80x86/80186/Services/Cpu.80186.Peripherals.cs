using ChipSelect80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.ChipSelect80186Constants;
using Timer80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Timer80186Constants;
using Interrupt80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Interrupt80186Constants;
using Peripheral80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Peripheral80186Constants;
using Cpu80186Timings = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Timings;
using static RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private ushort _peripheralRelocation = Peripheral80186Constants.ResetRelocation;

    private bool IsPeripheralAddress(int address, bool memory) =>
        ((_peripheralRelocation & Peripheral80186Constants.MemoryMapped) != 0) == memory &&
        (address >> Peripheral80186Constants.PageShift) == (_peripheralRelocation & (memory ? Peripheral80186Constants.MemoryPageMask : Peripheral80186Constants.IoPageMask));

    private ushort ReadPeripheral(int address)
    {
        var offset = address & Peripheral80186Constants.RegisterMask;
        if (offset == Peripheral80186Constants.RelocationRegister) return _peripheralRelocation;
        if (offset is >= ChipSelect80186Constants.UpperRegister and <= ChipSelect80186Constants.MiddleSizeRegister) return ReadChipSelectRegister(offset);
        if (offset is >= Interrupt80186Constants.Vector and <= Interrupt80186Constants.LastControl) return ReadInterruptRegister(offset);
        if (offset is >= Timer80186Constants.RegisterBase and <= Timer80186Constants.LastRegister) return ReadTimerRegister(offset);
        if (DecodeDmaRegister(offset, out var channel, out var register)) return ReadDmaRegister(channel, register);
        return 0;
    }

    private void WritePeripheral(int address, ushort value)
    {
        var offset = address & Peripheral80186Constants.RegisterMask;
        if (offset == Peripheral80186Constants.RelocationRegister) _peripheralRelocation = value;
        else if (offset is >= ChipSelect80186Constants.UpperRegister and <= ChipSelect80186Constants.MiddleSizeRegister) WriteChipSelectRegister(offset, value);
        else if (offset is >= Interrupt80186Constants.Vector and <= Interrupt80186Constants.LastControl) WriteInterruptRegister(offset, value);
        else if (offset is >= Timer80186Constants.RegisterBase and <= Timer80186Constants.LastRegister) WriteTimerRegister(offset, value);
        else if (DecodeDmaRegister(offset, out var channel, out var register)) WriteDmaRegister(channel, register, value);
    }

    private static ushort SwapPeripheralWord(ushort value) => (ushort)(value << Peripheral80186Constants.ByteShift | value >> Peripheral80186Constants.ByteShift);
    private static int PeripheralByteShift(int address) => (address & 1) * Peripheral80186Constants.ByteShift;
    private ushort ReadPeripheralWord(int address)
    {
        var value = ReadPeripheral(address);
        return (address & 1) == 0 ? value : SwapPeripheralWord(value);
    }
    private void WritePeripheralWord(int address, ushort value) =>
        WritePeripheral(address, (address & 1) == 0 ? value : SwapPeripheralWord(value));

    private ushort ReadInternalBus(int address, bool memory, bool word)
    {
        try
        {
            BeginExternalBus(address, memory, waitStates: false);
            return word ? ReadPeripheralWord(address) : (byte)(ReadPeripheral(address) >> PeripheralByteShift(address));
        }
        finally { EndExternalBus(); }
    }

    private void WriteInternalBus(int address, bool memory, bool word, ushort value)
    {
        try
        {
            BeginExternalBus(address, memory, waitStates: false);
            if (word) WritePeripheralWord(address, value);
            else WritePeripheral(address, (ushort)(value << PeripheralByteShift(address)));
        }
        finally { EndExternalBus(); }
    }

    private byte ReadExternalByte(int address, bool memory)
    {
        try
        {
            BeginExternalBus(address, memory);
            return memory ? read(address) : input((ushort)address);
        }
        finally { EndExternalBus(); }
    }

    private ushort ReadExternalWord(int address, bool memory)
    {
        try
        {
            BeginExternalBus(address, memory);
            return memory ? (ushort)(read(address) | read((address + 1) & AddressMask) << Peripheral80186Constants.ByteShift)
                : (ushort)(input((ushort)address) | input((ushort)(address + 1)) << Peripheral80186Constants.ByteShift);
        }
        finally { EndExternalBus(); }
    }

    private void WriteExternalByte(int address, bool memory, byte value)
    {
        try
        {
            BeginExternalBus(address, memory);
            if (memory) write(address, value); else output((ushort)address, value);
        }
        finally { EndExternalBus(); }
    }

    private void WriteExternalWord(int address, bool memory, ushort value)
    {
        try
        {
            BeginExternalBus(address, memory);
            if (memory)
            {
                write(address, (byte)value);
                write((address + 1) & AddressMask, (byte)(value >> Peripheral80186Constants.ByteShift));
            }
            else
            {
                output((ushort)address, (byte)value);
                output((ushort)(address + 1), (byte)(value >> Peripheral80186Constants.ByteShift));
            }
        }
        finally { EndExternalBus(); }
    }

    private byte ReadMemoryByte(int address) => IsPeripheralAddress(address, true)
        ? (byte)ReadInternalBus(address, true, false) : ReadExternalByte(address, true);

    private ushort ReadMemoryWord(int address)
    {
        if (IsPeripheralAddress(address, true)) return ReadInternalBus(address, true, true);
        if ((address & 1) == 0) return ReadExternalWord(address, true);
        _busPenalty += Cpu80186Timings.UnalignedWord;
        return (ushort)(ReadMemoryByte(address) | ReadMemoryByte((address + 1) & AddressMask) << Peripheral80186Constants.ByteShift);
    }

    private void WriteMemoryByte(int address, byte value)
    {
        if (IsPeripheralAddress(address, true)) WriteInternalBus(address, true, false, value);
        else WriteExternalByte(address, true, value);
    }

    private void WriteMemoryWord(int address, ushort value)
    {
        if (IsPeripheralAddress(address, true)) { WriteInternalBus(address, true, true, value); return; }
        if ((address & 1) == 0) { WriteExternalWord(address, true, value); return; }
        _busPenalty += Cpu80186Timings.UnalignedWord;
        WriteMemoryByte(address, (byte)value);
        WriteMemoryByte((address + 1) & AddressMask, (byte)(value >> Peripheral80186Constants.ByteShift));
    }

    public byte ReadIoByte(ushort port) => IsPeripheralAddress(port, false)
        ? (byte)ReadInternalBus(port, false, false) : ReadExternalByte(port, false);

    public ushort ReadIoWord(ushort port)
    {
        if (IsPeripheralAddress(port, false)) return ReadInternalBus(port, false, true);
        if ((port & 1) == 0) return ReadExternalWord(port, false);
        _busPenalty += Cpu80186Timings.UnalignedWord;
        return (ushort)(ReadIoByte(port) | ReadIoByte((ushort)(port + 1)) << Peripheral80186Constants.ByteShift);
    }

    public void WriteIoByte(ushort port, byte value)
    {
        if (IsPeripheralAddress(port, false)) WriteInternalBus(port, false, false, value);
        else WriteExternalByte(port, false, value);
    }

    private void WriteIoAccumulatorByte(ushort port)
    {
        // OUT AL présente aussi AH sur le bus interne 16 bits du 80186.
        if (IsPeripheralAddress(port, false)) WriteInternalBus(port, false, true, _registers[Ax]);
        else WriteExternalByte(port, false, (byte)_registers[Ax]);
    }

    public void WriteIoWord(ushort port, ushort value)
    {
        if (IsPeripheralAddress(port, false)) { WriteInternalBus(port, false, true, value); return; }
        if ((port & 1) == 0) { WriteExternalWord(port, false, value); return; }
        _busPenalty += Cpu80186Timings.UnalignedWord;
        WriteIoByte(port, (byte)value);
        WriteIoByte((ushort)(port + 1), (byte)(value >> Peripheral80186Constants.ByteShift));
    }

    private int EscapeInstruction()
    {
        if ((_peripheralRelocation & Peripheral80186Constants.EscapeTrap) != 0)
        {
            Interrupt(Peripheral80186Constants.EscapeVector, fault: true);
            return 0;
        }
        var operand = Decode(Fetch());
        if (!operand.Register) ReadWord(operand.Segment, operand.Offset);
        return Cpu80186Timings.Escape;
    }
}
