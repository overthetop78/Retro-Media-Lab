using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public void SwitchWordRam(byte mode)
    {
        Span<ushort> interleaved = MemoryMarshal.Cast<byte, ushort>(_wordRam2M.AsSpan());
        Span<ushort> bank0 = MemoryMarshal.Cast<byte, ushort>(WordRam[WordRamBank0].Span);
        Span<ushort> bank1 = MemoryMarshal.Cast<byte, ushort>(WordRam[WordRamBank1].Span);
        if ((mode & WordRam1MMode) != 0)
        {
            for (int i = 0; i < WordRamInterleavedPairs; i++)
            {
                int sourceIndex = i * WordRamInterleaveWidth;
                bank0[i] = interleaved[sourceIndex];
                bank1[i] = interleaved[sourceIndex + 1];
            }

            _bus.ApplyMemoryMapping(MceMemoryMapping.MainWordRam1MDirect);
            _bus.ApplyMemoryMapping(MceMemoryMapping.SubWordRam1MDirect);
        }
        else
        {
            for (int i = 0; i < WordRamInterleavedPairs; i++)
            {
                int destinationIndex = i * WordRamInterleaveWidth;
                interleaved[destinationIndex] = bank0[i];
                interleaved[destinationIndex + 1] = bank1[i];
            }

            _bus.ApplyMemoryMapping(MceMemoryMapping.MainWordRam2MAddress);
            _bus.ApplyMemoryMapping(MceMemoryMapping.SubWordRamOpenBus);
        }
    }
}
