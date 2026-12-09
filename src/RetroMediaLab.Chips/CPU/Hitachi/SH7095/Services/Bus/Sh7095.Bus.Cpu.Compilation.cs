using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;
using C = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    public readonly partial struct CpuBus
    {
        public long CodeVersion(uint address)
        {
            uint region = DecodeCompatibleRegion(address);
            if ((region) == 6) return owner._codeVersions[address >> 4 & 255];
            if (region >= 2) return -1;
            uint physical = address & C.PhysicalAddressMask;
            long external = owner._external.CodeVersion(physical);
            if (owner._cpuTransition != CpuTransition.None) AbortCpuTransition();
            if (owner._memoryMode == Sh7095MemoryMode.DirectMapped) return external;
            if (external < 0) return -1;
            long mode = (long)(owner._io[0x92] & 0x0f) << 48;
            if (address < 0x20000000 && (owner._io[0x92] & 1) != 0)
            {
                int line = owner.FindLine(physical);
                return line < 0 ? mode | (1L << 47) | (external & 0xffffffffL)
                    : mode | (long)line << 32 | owner._codeVersions[line];
            }
            return mode | (external & 0xffffffffL);
        }

        public ulong CodeEpoch(uint address)
        {
            uint region = DecodeCompatibleRegion(address);
            if ((region) == 6) return owner.CacheCodeEpoch;
            if (region >= 2) return 0;
            if (owner._memoryMode == Sh7095MemoryMode.DirectMapped) return ExternalCodeEpoch(address & C.PhysicalAddressMask);
            if (address < 0x20000000 && (owner._io[0x92] & 1) != 0)
                // ID may mix resident cache code and uncached mapped instructions in one block.
                return (owner._io[0x92] & 2) != 0 ? 0 : owner.CacheCodeEpoch;
            return ExternalCodeEpoch(address & C.PhysicalAddressMask);
        }

        private ulong ExternalCodeEpoch(uint physical)
        {
            ulong epoch = owner._external.CodeEpoch(physical);
            if (owner._cpuTransition != CpuTransition.None) AbortCpuTransition();
            return epoch;
        }

        public void MarkCode(uint start, int length)
        {
            owner.MarkCode(start, length);
            if (owner._cpuTransition != CpuTransition.None) AbortCpuTransition();
        }

        public uint FetchMapVersion => owner._fetchMapVersion;

        public bool TryMapFetch(uint address, out ReadOnlyMemory<byte> memory, out uint start, out int waitStates)
        {
            bool mapped = owner.TryMapFetch(address, out memory, out start, out waitStates);
            if (owner._cpuTransition != CpuTransition.None) AbortCpuTransition();
            return mapped;
        }
    }
}
