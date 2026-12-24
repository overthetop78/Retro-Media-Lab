using System.Numerics;
using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class AicaArmMemory
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal T ReadMemory<T>(uint address) where T : unmanaged, IBinaryInteger<T>
    {
        address &= AddressMask;
        if (address < RamWindowSize)
        {
            T value = *(T*)&_aica.Port.Ram[address & (_aica.Port.RamMask - (uint)(sizeof(T) - 1))];

            if (sizeof(T) == sizeof(uint) && (address & WordByteOffsetMask) != 0)
            {
                int shift = (int)(address & WordByteOffsetMask) * ByteBits;
                return (value >>> shift) | (value << (WordBits - shift));
            }
            else
            {
                return value;
            }
        }
        else
        {
            return ReadRegister<T>(address);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void WriteMemory<T>(uint address, T data) where T : unmanaged, IBinaryInteger<T>
    {
        address &= AddressMask;
        if (address < RamWindowSize)
        {
            *(T*)&_aica.Port.Ram[address & (_aica.Port.RamMask - (uint)(sizeof(T) - 1))] = data;
        }
        else
        {
            WriteRegister(address, data);
        }
    }
}
