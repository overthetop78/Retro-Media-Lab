using System;
using System.Linq;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static CompiledRegionImage CompileX86Region(IrRegion source,
        HostLayout layout, GuestMemoryLayout guestMemory, ServiceSet services,
        DispatchGeometry dispatch, NativeImage entryFrame)
    {
        if (layout.Target.Architecture != HostArchitecture.X86 ||
            HostTarget.Current.Architecture != HostArchitecture.X86 || entryFrame.Layout != layout.Key)
            throw Errors.Create(ErrorCode.Layout);
        IrRegion region = RegionOptimizer.Optimize(source, services);
        services.Verify(region, layout.Abi);
        var budget = new RegionBudgetPlan(region, layout.TimingModel);
        var allocation = new RegisterAllocation(region,
            AbiRegisters.X86Values, AbiRegisters.X86Vectors,
            layout.ReservedGeneral, layout.ReservedVector, general64: false);
        if (!layout.UsesVectorRegisters && allocation.UsedVector != 0)
            throw Errors.Create(ErrorCode.Layout);
        var preservation = new CallPreservation(region, allocation, layout.Abi);
        var assembler = new IntelAssembler(false);
        var values = new X86ValueEmitter(region, layout, allocation, assembler, preservation.CopyScratchOffset);
        var floating = new X86FloatingEmitter(region, layout, values, preservation.CopyScratchOffset);
        var control = new X86ControlEmitter(region, layout, values, dispatch, Materialize, Phi);
        var calls = new X86CallEmitter(region, layout, services, values, floating,
            control, preservation, budget, Materialize);
        var memory = new X86MemoryEmitter(region, layout, values, floating, guestMemory, calls.EmitMemory);
        // Emit the declared entry first without adding a dispatch jump.
        var entryOffsets = new int[region.Blocks.Length];
        int[] blockOrder = NativeBlockOrder(region);
        for (int ordinal = 0; ordinal < blockOrder.Length; ordinal++)
        {
            int id = blockOrder[ordinal];
            IrBlock block = region.Blocks[id];
            entryOffsets[id] = assembler.Code.Position;
            control.BeginBlock(id);
            for (int i = 0; i < block.Instructions.Length; i++)
            {
                IrInstruction instruction = block.Instructions[i];
                if (values.TryEmit(instruction) || floating.TryEmit(instruction) ||
                    control.TryEmit(instruction) || calls.TryEmit(id, i, instruction) ||
                    memory.TryEmit(id, i, instruction)) continue;
                throw Errors.Create(ErrorCode.Graph);
            }
            control.EndBlock(block, ordinal + 1 < blockOrder.Length ? blockOrder[ordinal + 1] : Limits.NoIndex);
        }
        memory.EmitColdPaths();
        control.EmitColdExits();
        floating.EmitLiterals();
        values.WideValues.EmitLiterals();
        FrameAction[] frame = entryFrame.Frame.ToArray();
        for (int i = 0; i < frame.Length; i++) frame[i] = frame[i] with { CodeOffset = 0 };
        var image = new NativeImage(layout, assembler.Code.Position, 0, Limits.NoIndex,
            entryFrame.StackBytes, frame, address => assembler.Code.Finish(address),
            entries: region.Entries.ToArray().Select(entry =>
                new NativeEntry(entry.Location, entryOffsets[entry.Block])).ToArray());
        return new(region, image, calls.SpillBytes);

        void Materialize(StateBinding binding)
        {
            var store = new IrInstruction(IrOp.StoreState, Value.None, binding.Value,
                Value.None, Value.None, Auxiliary: binding.Field);
            if (!values.TryEmit(store) && !floating.TryEmit(store))
                throw Errors.Create(ErrorCode.Graph);
        }
        void Phi(int predecessor, int successor)
        {
            CopyRequest[] copies = ParallelCopies.PhiEdge(region, predecessor, successor);
            foreach (PhysicalCopy copy in ParallelCopies.Schedule(copies, allocation,
                value => values.IsConstant(value, out _, out _), preservation.CopyScratchOffset))
            {
                if (copy.Type is DataType.F32 or DataType.F64 or DataType.V128) floating.Copy(copy);
                else values.CopyInteger(copy);
            }
        }
    }
}
