using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public void DmaWordRam0(uint length)
    {
        TransferWordRam(length, WordRam[WordRamBank0].Span[..WordRamBankSize]);
    }

    public void DmaWordRam1(uint length)
    {
        TransferWordRam(length, WordRam[WordRamBank1].Span[..WordRamBankSize]);
    }

    public void DmaWordRam2M(uint length)
    {
        TransferWordRam(length, _wordRam2M.AsSpan(0, WordRamSize));
    }

    private void TransferWordRam(uint length, Span<byte> destination)
    {
        unchecked
        {
            uint words = length >> 1;
            uint remaining = words << 1;
            int sourceOffset = CdcDataAddress.Word & CdcWindowWordMask;
            int destinationMask = destination.Length - 1;
            int destinationOffset = (_registers[TransferAddressRegister].Word << 3) & (destinationMask & ~1);
            _registers[TransferAddressRegister].Word += (ushort)(words >> 2);
            CdcDataAddress.Word += (ushort)remaining;
            ReadOnlySpan<byte> source = _bus.CdcRam.Span[..CdcWindowSize];
            while (remaining != 0)
            {
                int count = (int)Math.Min(remaining, (uint)Math.Min(source.Length - sourceOffset, destination.Length - destinationOffset));
                ReadOnlySpan<byte> input = source.Slice(sourceOffset, count);
                Span<byte> output = destination.Slice(destinationOffset, count);
                if (BitConverter.IsLittleEndian)
                {
                    BinaryPrimitives.ReverseEndianness(MemoryMarshal.Cast<byte, ushort>(input), MemoryMarshal.Cast<byte, ushort>(output));
                }
                else
                {
                    input.CopyTo(output);
                }

                remaining -= (uint)count;
                sourceOffset = (sourceOffset + count) & CdcWindowByteMask;
                destinationOffset = (destinationOffset + count) & destinationMask;
            }
        }
    }
}
