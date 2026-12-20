using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal readonly record struct CopyRequest(Value Source, Value Destination);
    internal readonly record struct PhysicalCopy(DataType Type, Value Constant,
        ValueLocation Source, ValueLocation Destination);

    internal static class ParallelCopies
    {
        private sealed class PendingCopy(DataType type, Value constant,
            ValueLocation source, ValueLocation destination)
        {
            internal readonly DataType Type = type;
            internal readonly Value Constant = constant;
            internal ValueLocation Source = source;
            internal readonly ValueLocation Destination = destination;
            internal PhysicalCopy Emit() => new(Type, Constant, Source, Destination);
        }

        internal static PhysicalCopy[] Schedule(ReadOnlySpan<CopyRequest> requests,
            RegisterAllocation allocation, Func<Value, bool> isConstant, int scratchOffset)
        {
            ArgumentNullException.ThrowIfNull(isConstant);
            if (scratchOffset < allocation.SpillBytes ||
                scratchOffset % Limits.CopyScratchBytes != 0)
                throw Errors.Create(ErrorCode.Layout);
            var pending = new List<PendingCopy>(requests.Length);
            foreach (CopyRequest request in requests)
            {
                if (request.Source.IsNone || request.Destination.IsNone ||
                    request.Source.Type != request.Destination.Type || isConstant(request.Destination))
                    throw Errors.Create(ErrorCode.Graph);
                Value constant = isConstant(request.Source) ? request.Source : Value.None;
                ValueLocation source = constant.IsNone ? allocation[request.Source] : default;
                ValueLocation destination = allocation[request.Destination];
                if (constant.IsNone && Same(source, request.Source.Type, destination, request.Destination.Type))
                    continue;
                foreach (PendingCopy other in pending)
                    if (Aliases(destination, request.Destination.Type, other.Destination, other.Type))
                        throw Errors.Create(ErrorCode.Layout);
                pending.Add(new(request.Source.Type, constant, source, destination));
            }
            return Solve(pending, scratchOffset);
        }

        internal static PhysicalCopy[] SchedulePhysical(ReadOnlySpan<PhysicalCopy> copies, int scratchOffset)
        {
            if (scratchOffset < 0 || scratchOffset % Limits.CopyScratchBytes != 0)
                throw Errors.Create(ErrorCode.Layout);
            var pending = new List<PendingCopy>(copies.Length);
            foreach (PhysicalCopy copy in copies)
            {
                if (copy.Constant.IsNone && Same(copy.Source, copy.Type, copy.Destination, copy.Type)) continue;
                foreach (PendingCopy other in pending)
                    if (Aliases(copy.Destination, copy.Type, other.Destination, other.Type))
                        throw Errors.Create(ErrorCode.Layout);
                pending.Add(new(copy.Type, copy.Constant, copy.Source, copy.Destination));
            }
            return Solve(pending, scratchOffset);
        }

        private static PhysicalCopy[] Solve(List<PendingCopy> pending, int scratchOffset)
        {
            var result = new List<PhysicalCopy>(pending.Count);
            var temporary = new ValueLocation(Limits.NoIndex, scratchOffset);
            while (pending.Count != 0)
            {
                bool emitted = false;
                for (int i = 0; i < pending.Count; i++)
                {
                    PendingCopy copy = pending[i];
                    bool needed = false;
                    for (int j = 0; j < pending.Count; j++)
                    {
                        PendingCopy reader = pending[j];
                        if (reader.Constant.IsNone &&
                            Aliases(copy.Destination, copy.Type, reader.Source, reader.Type))
                        {
                            needed = true;
                            break;
                        }
                    }
                    if (needed) continue;
                    result.Add(copy.Emit());
                    pending.RemoveAt(i);
                    emitted = true;
                    break;
                }
                if (emitted) continue;
                PendingCopy cycle = pending[0];
                if (!cycle.Constant.IsNone) throw Errors.Create(ErrorCode.Graph);
                result.Add(new(cycle.Type, Value.None, cycle.Source, temporary));
                ValueLocation saved = cycle.Source;
                foreach (PendingCopy reader in pending)
                    if (reader.Constant.IsNone && Same(reader.Source, reader.Type, saved, cycle.Type))
                        reader.Source = temporary;
            }
            return result.ToArray();
        }

        internal static CopyRequest[] PhiEdge(IrRegion region, int predecessor, int successor)
        {
            if ((uint)predecessor >= (uint)region.Blocks.Length ||
                (uint)successor >= (uint)region.Blocks.Length)
                throw Errors.Create(ErrorCode.Graph);
            var copies = new List<CopyRequest>();
            foreach (Phi phi in region.Blocks[successor].Phis)
            {
                bool found = false;
                foreach (PhiInput input in phi.Inputs)
                    if (input.Predecessor == predecessor)
                    {
                        if (found) throw Errors.Create(ErrorCode.Graph);
                        copies.Add(new(input.Value, phi.Result));
                        found = true;
                    }
                if (!found) throw Errors.Create(ErrorCode.Graph);
            }
            return copies.ToArray();
        }

        private static bool Same(ValueLocation a, DataType aType, ValueLocation b, DataType bType)
            => a.IsSpilled == b.IsSpilled && (a.IsSpilled
                ? a.SpillOffset == b.SpillOffset && Bytes(aType) == Bytes(bType)
                : a.Register == b.Register && Vector(aType) == Vector(bType));
        private static bool Aliases(ValueLocation a, DataType aType, ValueLocation b, DataType bType)
        {
            if (a.IsSpilled != b.IsSpilled) return false;
            if (!a.IsSpilled) return a.Register == b.Register && Vector(aType) == Vector(bType);
            return a.SpillOffset < (long)b.SpillOffset + Bytes(bType) &&
                b.SpillOffset < (long)a.SpillOffset + Bytes(aType);
        }
        private static bool Vector(DataType type)
            => type is DataType.F32 or DataType.F64 or DataType.V128;
    }
}
