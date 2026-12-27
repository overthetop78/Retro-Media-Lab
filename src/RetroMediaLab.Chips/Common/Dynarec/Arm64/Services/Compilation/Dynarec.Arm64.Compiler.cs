using System;
using System.Linq;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{




    internal static CompiledRegionImage CompileArmRegion(IrRegion source,
        HostLayout layout, GuestMemoryLayout guestMemory, ServiceSet services,
        DispatchGeometry dispatch, NativeImage entryFrame)
    {
        if (layout.Target.Architecture != HostArchitecture.Arm64 ||
            HostTarget.Current.Architecture != HostArchitecture.Arm64 || entryFrame.Layout != layout.Key)
            throw Errors.Create(ErrorCode.Layout);
        IrRegion region = RegionOptimizer.Optimize(source, services);
        services.Verify(region, layout.Abi);
        var budget = new RegionBudgetPlan(region, layout.TimingModel);
        var allocation = new RegisterAllocation(region,
            AbiRegisters.Arm64Values, AbiRegisters.Arm64Vectors,
            layout.ReservedGeneral, layout.ReservedVector);
        if (!layout.UsesVectorRegisters && allocation.UsedVector != 0)
            throw Errors.Create(ErrorCode.Layout);
        var preservation = new CallPreservation(region, allocation, layout.Abi);
        var assembler = new ArmAssembler();
        var values = new ArmValueEmitter(region, layout, allocation, assembler);
        var floating = new ArmFloatingEmitter(region, layout, values, preservation.CopyScratchOffset);
        var control = new ArmControlEmitter(region, layout, values, dispatch, Materialize, Phi);
        var calls = new ArmCallEmitter(region, layout, services, values, floating,
            control, preservation, budget, Materialize);
        var memory = new ArmMemoryEmitter(region, layout, values, floating, guestMemory, calls.EmitMemory);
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
        FrameAction[] frame = entryFrame.Frame.ToArray();
        for (int i = 0; i < frame.Length; i++) frame[i] = frame[i] with { CodeOffset = 0 };
        var image = new NativeImage(layout, assembler.Code.Position, 0, Limits.NoIndex,
            entryFrame.StackBytes, frame, assembler.Finish,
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

    internal static NativeImage EmitArmMissing(HostLayout layout, NativeImage entry)
    {
        if (layout.Target.Architecture != HostArchitecture.Arm64 || entry.Layout != layout.Key)
            throw Errors.Create(ErrorCode.Layout);
        var assembler = new ArmAssembler();
        assembler.MoveImmediate(ArmEncoding.Scratch, (uint)ExitReason.CodeMissing, false);
        assembler.Store(ArmEncoding.Scratch, layout.Context, ContextOffsets.Reason, sizeof(uint));
        assembler.Load(ArmEncoding.Scratch, layout.Context, ContextOffsets.ReturnAddress, sizeof(ulong), false, true);
        assembler.JumpRegister(ArmEncoding.Scratch);
        FrameAction[] frame = entry.Frame.ToArray();
        for (int i = 0; i < frame.Length; i++) frame[i] = frame[i] with { CodeOffset = 0 };
        return new NativeImage(layout, assembler.Code.Position, 0, Limits.NoIndex,
            entry.StackBytes, frame, assembler.Finish);
    }


    internal sealed class Arm64Backend : INativeBackend
    {
        public HostTarget Target { get; }
        internal Arm64Backend(HostTarget target)
        {
            if (target != HostTarget.Current || target.Architecture != HostArchitecture.Arm64)
                throw Errors.Create(ErrorCode.Target);
            Target = target;
        }
        public NativeImage CreateEntry(HostLayout layout) => EmitArmEntry(layout);
        public NativeImage CreateMissing(HostLayout layout, NativeImage entry) => EmitArmMissing(layout, entry);
        public CompiledRegionImage Compile(IrRegion region, HostLayout layout,
            GuestMemoryLayout memory, ServiceSet services, DispatchGeometry dispatch, NativeImage entry)
            => CompileArmRegion(region, layout, memory, services, dispatch, entry);
        public PublishedImage Publish(CodeArena.ArenaOwner owner,
            NativeImage image, int spillBytes, ServiceSet? services)
            => PublishImage(owner, image, spillBytes, services);
    }

}
