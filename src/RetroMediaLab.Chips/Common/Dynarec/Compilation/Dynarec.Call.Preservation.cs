using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class CallPreservation
    {
        private readonly Dictionary<(int Block, int Instruction), SavedRegister[]> _calls = [];
        internal int CopyScratchOffset { get; }
        internal int MemoryBufferOffset { get; }
        internal int SpillBytes { get; }
        internal ReadOnlySpan<SavedRegister> At(int block, int instruction)
            => _calls.TryGetValue((block, instruction), out SavedRegister[]? registers)
                ? registers : ReadOnlySpan<SavedRegister>.Empty;

        internal CallPreservation(IrRegion region, RegisterAllocation allocation, HostAbi abi)
        {
            CopyScratchOffset = HostAbi.Align(allocation.SpillBytes, Limits.CopyScratchBytes);
            MemoryBufferOffset = checked(CopyScratchOffset + Limits.CopyScratchBytes);
            int offset = checked(MemoryBufferOffset + Limits.CopyScratchBytes);
            var slots = new Dictionary<(bool Vector, int Register), int>();
            for (int b = 0; b < region.Blocks.Length; b++)
                for (int i = 0; i < region.Blocks[b].Instructions.Length; i++)
                {
                    if (region.Blocks[b].Instructions[i].Op is not
                        (IrOp.Service or IrOp.LoadMemory or IrOp.StoreMemory)) continue;
                    var saved = new List<SavedRegister>();
                    var seen = new HashSet<(bool Vector, int Register)>();
                    foreach (Value value in allocation.CallLive(b, i))
                    {
                        ValueLocation location = allocation[value];
                        if (location.IsSpilled) continue;
                        bool vector = value.Type is DataType.F32 or DataType.F64 or DataType.V128;
                        ulong mask = vector ? abi.VectorSaveMask : abi.GeneralSaveMask;
                        if ((mask & (1UL << location.Register)) != 0 &&
                            (!vector || abi.PreservedVectorBytes >= Bytes(value.Type))) continue;
                        var key = (vector, location.Register);
                        if (!seen.Add(key)) continue;
                        if (!slots.TryGetValue(key, out int slot))
                        {
                            int bytes = vector ? Limits.CopyScratchBytes : abi.PointerBytes;
                            offset = HostAbi.Align(offset, bytes);
                            slot = offset;
                            offset = checked(offset + bytes);
                            slots.Add(key, slot);
                        }
                        saved.Add(new(vector, location.Register, slot));
                    }
                    if (saved.Count != 0) _calls.Add((b, i), saved.ToArray());
                }
            SpillBytes = HostAbi.Align(offset, Limits.StorageAlignmentBytes);
        }
    }
}
