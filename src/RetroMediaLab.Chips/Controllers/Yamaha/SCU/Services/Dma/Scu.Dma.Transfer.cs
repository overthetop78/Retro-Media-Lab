using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private void DoDma(uint readAddress, uint readAdd, uint writeAddress, uint writeAdd, uint transferSize)
    {
        if (readAdd == 0)
        {
#if OPTIMIZED_DMA
            if (readAddress == 0x25818000 && writeAdd == 4 && DmaMemory is { } memory && memory.TryCopyCd(writeAddress, transferSize))
            {
                _bus.NotifyMemoryWrite(writeAddress, transferSize);
                return;
            }
#endif
            bool constantSource = ((readAddress & 0x1FF00000) == 0x00200000) || ((readAddress & 0x1E000000) == 0x06000000) || ((readAddress & 0x1FF00000) == 0x05A00000) || ((readAddress & 0x1DF00000) == 0x05C00000);
            if ((writeAddress & 0x1FFFFFFF) >= 0x5A00000 && (writeAddress & 0x1FFFFFFF) < 0x5FF0000)
            {
                if (constantSource)
                {
                    uint counter = 0;
                    uint val;
                    if ((readAddress & 2) != 0)
                    {
                        val = (uint)_bus.ReadWord(readAddress) << 16 | _bus.ReadWord(readAddress + 2);
                    }
                    else
                    {
                        val = _bus.ReadLong(readAddress);
                    }

                    while (counter < transferSize)
                    {
                        _bus.WriteWord(writeAddress, (ushort)(val >> 16));
                        writeAddress += writeAdd;
                        _bus.WriteWord(writeAddress, unchecked((ushort)val));
                        writeAddress += writeAdd;
                        counter += 4;
                    }
                }
                else
                {
                    uint counter = 0;
                    while (counter < transferSize)
                    {
                        uint tmp = _bus.ReadLong(readAddress);
                        _bus.WriteWord(writeAddress, (ushort)(tmp >> 16));
                        writeAddress += writeAdd;
                        _bus.WriteWord(writeAddress, unchecked((ushort)tmp));
                        writeAddress += writeAdd;
                        readAddress += readAdd;
                        counter += 4;
                    }
                }
            }
            else
            {
                uint start = writeAddress;
                if (constantSource)
                {
                    uint val = _bus.ReadLong(readAddress);
                    uint counter = 0;
                    while (counter < transferSize)
                    {
                        _bus.WriteLong(writeAddress, val);
                        readAddress += readAdd;
                        writeAddress += writeAdd;
                        counter += 4;
                    }
                }
                else
                {
                    uint counter = 0;
                    while (counter < transferSize)
                    {
                        _bus.WriteLong(writeAddress, _bus.ReadLong(readAddress));
                        readAddress += readAdd;
                        writeAddress += writeAdd;
                        counter += 4;
                    }
                }

                _bus.NotifyMemoryWrite(start, writeAddress - start);
            }
        }
        else
        {
#if OPTIMIZED_DMA
            int sourceType = DmaMemoryType[(readAddress & 0x1FF80000) >> 19];
            int destinationType = DmaMemoryType[(writeAddress & 0x1FF80000) >> 19];
            if (writeAdd == ((destinationType & 2) != 0 ? 2u : 4u))
            {
                ReadOnlySpan<byte> source = DmaMemoryPointer(readAddress);
                Span<byte> destination = DmaMemoryPointer(writeAddress);
                if (transferSize <= (uint)source.Length && transferSize <= (uint)destination.Length)
                {
                    source = source[..(int)transferSize];
                    destination = destination[..(int)transferSize];
                    if (!BitConverter.IsLittleEndian)
                    {
                        if ((sourceType & 0x30) != 0 && (destinationType & 0x30) != 0)
                        {
                            source.CopyTo(destination);
                            if (destinationType == 0x24)
                                _bus.NotifyMemoryWrite(writeAddress, transferSize);
                            else if (destinationType == 0x22)
                                DmaMemory!.NotifySoundRamWrite(writeAddress & 0x7FFFF, transferSize);
                            return;
                        }
                    }
                    else if ((sourceType & destinationType & 0x10) != 0)
                    {
                        source.CopyTo(destination);
                        return;
                    }
                    else if ((sourceType & destinationType & 0x20) != 0)
                    {
                        source.CopyTo(destination);
                        if (destinationType == 0x24)
                            _bus.NotifyMemoryWrite(writeAddress, transferSize);
                        else if (destinationType == 0x22)
                            DmaMemory!.NotifySoundRamWrite(writeAddress & 0x7FFFF, transferSize);
                        return;
                    }
                    else if ((sourceType | destinationType) >> 4 == 3)
                    {
                        if (((readAddress | writeAddress) & 2) != 0)
                        {
                            if ((transferSize & 1) == 0)
                            {
                                ReadOnlySpan<ushort> source16 = MemoryMarshal.Cast<byte, ushort>(source);
                                Span<ushort> destination16 = MemoryMarshal.Cast<byte, ushort>(destination);
                                int index = 0;
                                for (; index + 3 < source16.Length; index += 4)
                                {
                                    ushort val0 = BinaryPrimitives.ReverseEndianness(source16[index]);
                                    ushort val1 = BinaryPrimitives.ReverseEndianness(source16[index + 1]);
                                    ushort val2 = BinaryPrimitives.ReverseEndianness(source16[index + 2]);
                                    ushort val3 = BinaryPrimitives.ReverseEndianness(source16[index + 3]);
                                    destination16[index] = val0;
                                    destination16[index + 1] = val1;
                                    destination16[index + 2] = val2;
                                    destination16[index + 3] = val3;
                                }
                                for (; index < source16.Length; index++)
                                    destination16[index] = BinaryPrimitives.ReverseEndianness(source16[index]);
                                return;
                            }
                        }
                        else if ((transferSize & 3) == 0)
                        {
                            ReadOnlySpan<uint> source32 = MemoryMarshal.Cast<byte, uint>(source);
                            Span<uint> destination32 = MemoryMarshal.Cast<byte, uint>(destination);
                            int index = 0;
                            for (; index + 3 < source32.Length; index += 4)
                            {
                                uint val0 = ByteSwap16(source32[index]);
                                uint val1 = ByteSwap16(source32[index + 1]);
                                uint val2 = ByteSwap16(source32[index + 2]);
                                uint val3 = ByteSwap16(source32[index + 3]);
                                destination32[index] = val0;
                                destination32[index + 1] = val1;
                                destination32[index + 2] = val2;
                                destination32[index + 3] = val3;
                            }
                            for (; index < source32.Length; index++)
                                destination32[index] = ByteSwap16(source32[index]);
                            return;
                        }
                    }
                }
            }
#endif
            if ((writeAddress & 0x1FFFFFFF) >= 0x5A00000 && (writeAddress & 0x1FFFFFFF) < 0x5FF0000)
            {
                uint counter = 0;
                if ((readAddress & 2) != 0)
                {
                    ushort tmp = _bus.ReadWord(readAddress);
                    _bus.WriteWord(writeAddress, tmp);
                    writeAddress += writeAdd;
                    readAddress += 2;
                    counter += 2;
                }

                if (transferSize >= 3)
                {
                    while (counter < transferSize - 2)
                    {
                        uint tmp = _bus.ReadLong(readAddress);
                        _bus.WriteWord(writeAddress, (ushort)(tmp >> 16));
                        writeAddress += writeAdd;
                        _bus.WriteWord(writeAddress, unchecked((ushort)tmp));
                        writeAddress += writeAdd;
                        readAddress += 4;
                        counter += 4;
                    }
                }

                if (counter < transferSize)
                {
                    ushort tmp = _bus.ReadWord(readAddress);
                    _bus.WriteWord(writeAddress, tmp);
                    writeAddress += writeAdd;
                    readAddress += 2;
                    counter += 2;
                }
            }
            else
            {
                uint counter = 0;
                uint start = writeAddress;
                while (counter < transferSize)
                {
                    _bus.WriteLong(writeAddress, _bus.ReadLong(readAddress));
                    readAddress += 4;
                    writeAddress += writeAdd;
                    counter += 4;
                }

                _bus.NotifyMemoryWrite(start, writeAddress - start);
            }
        }
    }
}
