using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Contracts;
using RetroMediaLab.Chips.CPU.Hitachi.SH7095.Enums;
using Sh7095Constants = RetroMediaLab.Chips.CPU.Hitachi.SH7095.Constants.Sh7095Constants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH7095.Services;

public sealed partial class Sh7095
{
    internal readonly partial struct CpuBus
    {
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public long CodeVersion(uint address)
        {
            if (address >= 0x40000000u)
                return (address >> 29) == 6 ? owner._codeVersions[address >> 4 & 255] : -1;
            uint physical = address & Sh7095Constants.PhysicalAddressMask;
            long external = owner._external.CodeVersion(physical);
            if (owner._cpuTransition != CpuTransition.None) AbortCpuTransition();
            if (owner._memoryMode == Sh7095MemoryMode.DirectMapped) return external;
            if (external < 0) return -1;
            byte ccr = owner._io[0x92];
            long mode = (long)(ccr & 0x0f) << 48;
            if (address < 0x20000000u && (ccr & 1) != 0)
            {
                int line = owner.FindLine(physical);
                return line < 0 ? mode | (1L << 47) | (external & 0xffffffffL)
                    : mode | ((long)line << 32) | owner._codeVersions[line];
            }
            return mode | (external & 0xffffffffL);
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public ulong CodeEpoch(uint address)
        {
            if (address >= 0x40000000u)
                return (address >> 29) == 6 ? owner.CacheCodeEpoch : 0;
            if (address < 0x20000000u && owner._memoryMode != Sh7095MemoryMode.DirectMapped)
            {
                byte ccr = owner._io[0x92];
                // ID may mix resident cache code and uncached mapped instructions in one block.
                if ((ccr & 1) != 0) return (ccr & 2) != 0 ? 0 : owner.CacheCodeEpoch;
            }
            return ExternalCodeEpoch(address & Sh7095Constants.PhysicalAddressMask);
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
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

        public bool TryMapInstructionWords(uint address, out ReadOnlyMemory<byte> memory, out uint start)
            => owner.TryMapInstructionWords(address, out memory, out start);

        public bool TryMapFetch(uint address, out ReadOnlyMemory<byte> memory, out uint start, out int waitStates)
        {
            bool mapped = owner.TryMapFetch(address, out memory, out start, out waitStates);
            if (owner._cpuTransition != CpuTransition.None) AbortCpuTransition();
            return mapped;
        }
    }
}
