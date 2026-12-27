using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static NativeImage EmitX64Entry(HostLayout layout)
    {
        if (layout.Target.Architecture != HostArchitecture.X64)
            throw Errors.Create(ErrorCode.Target);
        var assembler = new IntelAssembler(true);
        CodeBuffer code = assembler.Code;
        var actions = new List<FrameAction>();
        var epilogueActions = new List<FrameAction>();
        ReadOnlySpan<int> general = layout.Abi.SavedGeneral;
        ReadOnlySpan<int> vectors = layout.UsesVectorRegisters
            ? layout.Abi.SavedVectors : ReadOnlySpan<int>.Empty;
        int pushed = checked(general.Length * layout.Abi.PointerBytes);
        int payload = checked(layout.OutgoingBytes +
            vectors.Length * Limits.X64PreservedVectorBytes);
        int frameBytes = layout.Abi.CallFrameBytes(payload, pushed);
        int stack = Limits.X86StackRegister;
        foreach (int register in general)
        {
            assembler.Push(register);
            actions.Add(new(code.Position, FrameActionKind.PushGeneral,
                register, layout.Abi.PointerBytes, 0));
        }
        if (frameBytes != 0)
        {
            assembler.ArithmeticImmediate(IrOp.Subtract, stack, frameBytes, true);
            actions.Add(new(code.Position, FrameActionKind.Allocate,
                Limits.NoIndex, frameBytes, 0));
        }
        for (int i = 0; i < vectors.Length; i++)
        {
            int offset = checked(layout.OutgoingBytes + i * Limits.X64PreservedVectorBytes);
            assembler.VectorMemory(false, vectors[i], stack, offset);
            actions.Add(new(code.Position, FrameActionKind.SaveVector,
                vectors[i], Limits.X64PreservedVectorBytes, offset));
        }
        int prologueBytes = code.Position;
        int contextArgument = layout.Abi.Layout([DataType.I64])[0].Register;
        assembler.Move(layout.Context, contextArgument, true);
        assembler.Load(layout.State, layout.Context, ContextOffsets.State, sizeof(ulong), false, true);
        assembler.Load(layout.Spills, layout.Context, ContextOffsets.Spills, sizeof(ulong), false, true);
        assembler.Load(layout.Memory, layout.Context, ContextOffsets.Memory, sizeof(ulong), false, true);
        assembler.Load(layout.Budget, layout.Context, ContextOffsets.Budget, sizeof(ulong), false, true);
        assembler.Load(layout.Executed, layout.Context, ContextOffsets.Executed, sizeof(ulong), false, true);
        if (layout.GuestFloatingEnvironment)
        {
            assembler.FloatingControl(false, layout.Context, ContextOffsets.HostMxcsr);
            assembler.FloatingControl(true, layout.Context, ContextOffsets.GuestMxcsr);
        }
        int epilogue = code.Label();
        assembler.LoadAddress(IntelRegisters.Accumulator, epilogue);
        assembler.Store(IntelRegisters.Accumulator, layout.Context,
            ContextOffsets.ReturnAddress, sizeof(ulong));
        assembler.Load(IntelRegisters.Accumulator, layout.Context,
            ContextOffsets.DispatchAddress, sizeof(ulong), false, true);
        assembler.JumpRegister(IntelRegisters.Accumulator);

        code.Bind(epilogue);
        int epilogueOffset = code.Position;
        assembler.Store(layout.Budget, layout.Context, ContextOffsets.Budget, sizeof(ulong));
        assembler.Store(layout.Executed, layout.Context, ContextOffsets.Executed, sizeof(ulong));
        if (layout.GuestFloatingEnvironment)
        {
            assembler.FloatingControl(false, layout.Context, ContextOffsets.GuestMxcsr);
            assembler.FloatingControl(true, layout.Context, ContextOffsets.HostMxcsr);
        }
        for (int i = vectors.Length - 1; i >= 0; i--)
        {
            int offset = checked(layout.OutgoingBytes + i * Limits.X64PreservedVectorBytes);
            assembler.VectorMemory(true, vectors[i], stack, offset);
            epilogueActions.Add(new(code.Position, FrameActionKind.RestoreVector,
                vectors[i], Limits.X64PreservedVectorBytes, offset));
        }
        if (frameBytes != 0)
        {
            assembler.ArithmeticImmediate(IrOp.Add, stack, frameBytes, true);
            epilogueActions.Add(new(code.Position, FrameActionKind.Release, Limits.NoIndex, frameBytes, 0));
        }
        for (int i = general.Length - 1; i >= 0; i--)
        {
            assembler.Pop(general[i]);
            epilogueActions.Add(new(code.Position, FrameActionKind.PopGeneral, general[i], sizeof(ulong), 0));
        }
        assembler.Return();
        return new NativeImage(layout, code.Position, prologueBytes, epilogueOffset,
            checked(pushed + frameBytes), actions.ToArray(), address => code.Finish(address), epilogueActions.ToArray());
    }

    internal static NativeImage EmitX64Missing(HostLayout layout, NativeImage entry)
    {
        if (layout.Target.Architecture != HostArchitecture.X64 || entry.Layout != layout.Key)
            throw Errors.Create(ErrorCode.Layout);
        var assembler = new IntelAssembler(true);
        assembler.MoveImmediate(IntelRegisters.Accumulator, (uint)ExitReason.CodeMissing, false);
        assembler.Store(IntelRegisters.Accumulator, layout.Context, ContextOffsets.Reason, sizeof(uint));
        assembler.Load(IntelRegisters.Accumulator, layout.Context,
            ContextOffsets.ReturnAddress, sizeof(ulong), false, true);
        assembler.JumpRegister(IntelRegisters.Accumulator);
        FrameAction[] frame = entry.Frame.ToArray();
        for (int i = 0; i < frame.Length; i++) frame[i] = frame[i] with { CodeOffset = 0 };
        return new NativeImage(layout, assembler.Code.Position, 0, Limits.NoIndex,
            entry.StackBytes, frame, address => assembler.Code.Finish(address));
    }
}
