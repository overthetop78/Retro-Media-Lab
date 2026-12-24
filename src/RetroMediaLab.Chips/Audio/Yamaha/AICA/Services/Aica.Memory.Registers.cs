using RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Dsp;
using RetroMediaLab.Chips.Common.Registers;
using System.Diagnostics;
using System.Numerics;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class AicaMemory
{
    internal T ReadRegisterInternal<T>(uint address) where T : unmanaged, IBinaryInteger<T>
    {
        address &= RegisterAddressMask;
        if (address >= CommonDataAddress && address < CommonRegisterEnd)
        {
            if (address is Aica.MidiInputRegisterAddress or Aica.MidiStatusRegisterAddress)
                _aica.ReadMidiRegister(sizeof(T) != 1 || address == Aica.MidiInputRegisterAddress);
            else
                _aica.SoundGenerator.ReadChannelMonitor(address, sizeof(T) == 1);
        }
        else if (address >= DspStateRegisterAddress && address < DspStateRegisterEnd)
        {
            if ((address & DspReservedHalfwordMask) != 0)
            {
                Trace.TraceInformation($"{DspReadLabel}[{address:x}] & {DspReservedHalfwordMask:x} != 0");
                return T.Zero;
            }

            Debug.WriteLine($"{DspReadLabel}[{address:x}] ->");
            var state = (AicaDsp.DspState*)_aica.Dsp.StateAddress;
            uint value;
            if (address < DspMixRegisterAddress)
            {
                value = unchecked((uint)(address < DspMemoryRegisterAddress
                    ? state->TEMP[(address - DspStateRegisterAddress) / DspStateRegisterStride]
                    : state->MEMS[(address - DspMemoryRegisterAddress) / DspStateRegisterStride]));
                if ((address & DspUpperHalfwordMask) != 0)
                    value = (value >> RegisterByteBits) & ushort.MaxValue;
                else
                    value &= byte.MaxValue;
            }
            else
            {
                value = unchecked((uint)state->MIXS[(address - DspMixRegisterAddress) / DspStateRegisterStride]);
                if ((address & DspUpperHalfwordMask) != 0)
                    value = (value >> DspMixLowBits) & ushort.MaxValue;
                else
                    value &= DspMixLowMask;
            }

            if (sizeof(T) == 1)
            {
                if ((address & 1) != 0)
                    value >>= RegisterByteBits;
                else
                    value &= byte.MaxValue;
            }

            return T.CreateTruncating(value);
        }

        return RegisterMemory.Read<T>(Registers, address);
    }

    private void WriteCommonRegister8(uint register, byte data)
    {
        RegisterMemory.Write(Registers, register, data);
        if (register == RingControlAddress || register == RingControlAddress + 1)
        {
            _aica.Dsp.RefreshRingBuffer();
        }
        else if (register == MidiOutputAddress)
        {
            if (_midiReceiver is not null)
                _midiReceiver(data);
        }
    }

    internal void WriteRegisterInternal<T>(uint address, T data) where T : unmanaged, IBinaryInteger<T>
    {
        int size = sizeof(T);
        address &= RegisterAddressMask;
        uint bits = uint.CreateTruncating(data);

        if (address < DspOutputVolumeAddress)
        {
            uint channel = address >> ChannelRegisterShift;
            uint register = address & ChannelRegisterMask;
            RegisterMemory.Write(Registers, address, data);
            _aica.SoundGenerator.WriteChannelReg(channel, register, size);
            return;
        }

        if (address < CommonDataAddress)
        {
            RegisterMemory.Write(Registers, address, data);
            return;
        }

        if (address < CommonRegisterEnd)
        {
            WriteCommonRegister8(address, (byte)(bits & byte.MaxValue));
            if (size == 2)
                WriteCommonRegister8(address + 1, (byte)(bits >> RegisterByteBits));
            return;
        }

        if (address >= DspDataAddress)
        {
            if ((address & DspReservedHalfwordMask) != 0)
            {
                Trace.TraceInformation($"{DspWriteLabel}[{address:x}] & {DspReservedHalfwordMask:x} != 0");
                return;
            }

            if (address >= DspStateRegisterAddress && address < DspStateRegisterEnd)
            {
                var state = (AicaDsp.DspState*)_aica.Dsp.StateAddress;
                if (address < DspMixRegisterAddress)
                {
                    ref int value = ref (address < DspMemoryRegisterAddress
                        ? ref state->TEMP[(address - DspStateRegisterAddress) / DspStateRegisterStride]
                        : ref state->MEMS[(address - DspMemoryRegisterAddress) / DspStateRegisterStride]);
                    if ((address & DspUpperHalfwordMask) != 0)
                    {
                        if (size == 1)
                        {
                            if ((address & 1) != 0)
                                value = (value & ushort.MaxValue) | ((unchecked((int)bits) << SignedBytePromotionShift) >> RegisterByteBits);
                            else
                                value = (value & DspTemporaryUpperByteMask) | (int)((bits & byte.MaxValue) << RegisterByteBits);
                        }
                        else
                        {
                            value = (value & byte.MaxValue) | ((unchecked((int)bits) << RegisterHalfwordBits) >> RegisterByteBits);
                        }
                    }
                    else
                    {
                        if (size != 1 || (address & 1) == 0)
                            value = (value & ~byte.MaxValue) | (int)(bits & byte.MaxValue);
                    }
                    Debug.WriteLine($"{DspWriteLabel} {DspTemporaryMemoryLabel}<{size}>[{address:x}] <- {value}");
                }
                else
                {
                    ref int value = ref state->MIXS[(address - DspMixRegisterAddress) / DspStateRegisterStride];
                    if ((address & DspUpperHalfwordMask) != 0)
                    {
                        if (size == 1)
                        {
                            if ((address & 1) != 0)
                                value = (value & DspMixLowerByteMask) | ((unchecked((int)bits) << SignedBytePromotionShift) >> DspMixUpperByteShift);
                            else
                                value = (value & DspMixUpperByteMask) | (int)((bits & byte.MaxValue) << DspMixLowBits);
                        }
                        else
                        {
                            value = (value & DspMixLowMask) | ((unchecked((int)bits) << RegisterHalfwordBits) >> DspMixUpperByteShift);
                        }
                    }
                    else
                    {
                        if (size != 1 || (address & 1) == 0)
                            value = (value & ~DspMixLowMask) | (int)(bits & DspMixLowMask);
                    }
                    Debug.WriteLine($"{DspWriteLabel} {DspMixLabel}<{size}>[{address:x}] <- {value}");
                }

                return;
            }

            T previous = RegisterMemory.Read<T>(Registers, address);
            RegisterMemory.Write(Registers, address, data);
            // Every stored bit also participates in whole-program stopped/IsZero detection.
            if (previous != data)
            {
                _aica.Dsp.WriteProg(address);
            }
            return;
        }

        _aica.WriteTimerAndInterruptRegister(address, data);
    }
}
