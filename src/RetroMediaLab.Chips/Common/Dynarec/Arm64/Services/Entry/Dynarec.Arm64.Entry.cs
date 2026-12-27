using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static NativeImage EmitArmEntry(HostLayout layout)
    {
        if (layout.Target.Architecture != HostArchitecture.Arm64)
            throw Errors.Create(ErrorCode.Target);
        var assembler = new ArmAssembler();
        CodeBuffer code = assembler.Code;
        var actions = new List<FrameAction>();
        var epilogueActions = new List<FrameAction>();
        int stack = Limits.Arm64StackRegister;
        assembler.PushPair(Limits.Arm64FrameRegister, Limits.Arm64LinkRegister);
        actions.Add(new(code.Position, FrameActionKind.PushPairGeneral,
            Limits.Arm64FrameRegister, Limits.StackAlignment, 0, Limits.Arm64LinkRegister));
        assembler.AddImmediate(Limits.Arm64FrameRegister, stack, 0, true);
        actions.Add(new(code.Position, FrameActionKind.SetFrame, Limits.Arm64FrameRegister, 0, 0));
        for (int first = ArmEncoding.FirstCalleeSaved; first < Limits.Arm64FrameRegister; first += 2)
        {
            assembler.PushPair(first, first + 1);
            actions.Add(new(code.Position, FrameActionKind.PushPairGeneral,
                first, Limits.StackAlignment, 0, first + 1));
        }
        ReadOnlySpan<int> vectors = layout.UsesVectorRegisters
            ? layout.Abi.SavedVectors : ReadOnlySpan<int>.Empty;
        int vectorBytes = checked(vectors.Length * Limits.Arm64PreservedVectorBytes);
        int frameBytes = checked(vectorBytes + layout.OutgoingBytes);
        if (frameBytes != 0)
        {
            assembler.AddImmediate(stack, stack, frameBytes, true, true);
            actions.Add(new(code.Position, FrameActionKind.Allocate, Limits.NoIndex, frameBytes, 0));
            for (int i = 0; i < vectors.Length; i += 2)
            {
                int offset = checked(layout.OutgoingBytes + i * Limits.Arm64PreservedVectorBytes);
                assembler.DoublePair(false, vectors[i], vectors[i + 1], stack, offset);
                actions.Add(new(code.Position, FrameActionKind.SaveVectorPair,
                    vectors[i], Limits.StackAlignment, offset, vectors[i + 1]));
            }
        }
        int prologueBytes = code.Position;
        int contextArgument = layout.Abi.Layout([DataType.I64])[0].Register;
        assembler.Move(layout.Context, contextArgument, true);
        assembler.Load(layout.State, layout.Context, ContextOffsets.State, sizeof(ulong), false, true);
        assembler.Load(layout.Spills, layout.Context, ContextOffsets.Spills, sizeof(ulong), false, true);
        assembler.Load(layout.Memory, layout.Context, ContextOffsets.Memory, sizeof(ulong), false, true);
        assembler.Load(layout.Budget, layout.Context, ContextOffsets.Budget, sizeof(ulong), false, true);
        assembler.Load(layout.Executed, layout.Context, ContextOffsets.Executed, sizeof(ulong), false, true);
        if (layout.GuestFloatingEnvironment) SwapArmEnvironment(assembler, layout.Context, true);
        int epilogue = code.Label();
        assembler.LoadAddress(ArmEncoding.Scratch, epilogue);
        assembler.Store(ArmEncoding.Scratch, layout.Context, ContextOffsets.ReturnAddress, sizeof(ulong));
        assembler.Load(ArmEncoding.Scratch, layout.Context, ContextOffsets.DispatchAddress, sizeof(ulong), false, true);
        assembler.JumpRegister(ArmEncoding.Scratch);

        code.Bind(epilogue);
        int epilogueOffset = code.Position;
        assembler.Store(layout.Budget, layout.Context, ContextOffsets.Budget, sizeof(ulong));
        assembler.Store(layout.Executed, layout.Context, ContextOffsets.Executed, sizeof(ulong));
        if (layout.GuestFloatingEnvironment) SwapArmEnvironment(assembler, layout.Context, false);
        if (frameBytes != 0)
        {
            for (int i = 0; i < vectors.Length; i += 2)
            {
                int offset = checked(layout.OutgoingBytes + i * Limits.Arm64PreservedVectorBytes);
                assembler.DoublePair(true, vectors[i], vectors[i + 1], stack, offset);
                epilogueActions.Add(new(code.Position, FrameActionKind.RestoreVectorPair,
                    vectors[i], Limits.StackAlignment, offset, vectors[i + 1]));
            }
            assembler.AddImmediate(stack, stack, frameBytes, true);
            epilogueActions.Add(new(code.Position, FrameActionKind.Release, Limits.NoIndex, frameBytes, 0));
        }
        for (int first = Limits.Arm64FrameRegister - 2; first >= ArmEncoding.FirstCalleeSaved; first -= 2)
        {
            assembler.PopPair(first, first + 1);
            epilogueActions.Add(new(code.Position, FrameActionKind.PopPairGeneral,
                first, Limits.StackAlignment, 0, first + 1));
        }
        assembler.PopPair(Limits.Arm64FrameRegister, Limits.Arm64LinkRegister);
        epilogueActions.Add(new(code.Position, FrameActionKind.PopPairGeneral,
            Limits.Arm64FrameRegister, Limits.StackAlignment, 0, Limits.Arm64LinkRegister));
        assembler.Return();
        int generalBytes = checked((Limits.Arm64LinkRegister - ArmEncoding.FirstCalleeSaved + 1) * sizeof(ulong));
        return new NativeImage(layout, code.Position, prologueBytes, epilogueOffset,
            checked(generalBytes + frameBytes), actions.ToArray(), assembler.Finish, epilogueActions.ToArray());
    }

    private static void SwapArmEnvironment(ArmAssembler assembler, int context, bool enter)
    {
        int scratch = ArmEncoding.Scratch;
        assembler.FloatingControl(false, false, scratch);
        assembler.Store(scratch, context, enter ? ContextOffsets.HostFpcr : ContextOffsets.GuestFpcr, sizeof(ulong));
        assembler.FloatingControl(false, true, scratch);
        assembler.Store(scratch, context, enter ? ContextOffsets.HostFpsr : ContextOffsets.GuestFpsr, sizeof(ulong));
        assembler.Load(scratch, context, enter ? ContextOffsets.GuestFpcr : ContextOffsets.HostFpcr, sizeof(ulong), false, true);
        assembler.FloatingControl(true, false, scratch);
        assembler.Load(scratch, context, enter ? ContextOffsets.GuestFpsr : ContextOffsets.HostFpsr, sizeof(ulong), false, true);
        assembler.FloatingControl(true, true, scratch);
    }
}
