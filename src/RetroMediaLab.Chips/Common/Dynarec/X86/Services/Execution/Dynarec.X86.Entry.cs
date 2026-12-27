using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static NativeImage EmitX86Entry(HostLayout layout)
    {
        if (layout.Target.Architecture != HostArchitecture.X86)
            throw Errors.Create(ErrorCode.Target);
        var assembler = new IntelAssembler(false);
        CodeBuffer code = assembler.Code;
        var actions = new List<FrameAction>();
        var epilogueActions = new List<FrameAction>();
        int stack = Limits.X86StackRegister;
        int frame = Limits.X86FrameRegister;
        assembler.Push(frame);
        actions.Add(new(code.Position, FrameActionKind.PushGeneral, frame, sizeof(uint), 0));
        assembler.Move(frame, stack, false);
        actions.Add(new(code.Position, FrameActionKind.SetFrame, frame, 0, 0));
        foreach (int register in layout.Abi.SavedGeneral)
        {
            if (register == frame) continue;
            assembler.Push(register);
            actions.Add(new(code.Position, FrameActionKind.PushGeneral, register, sizeof(uint), 0));
        }
        // Keep a conventional EBP chain and align independently of the caller.
        assembler.ArithmeticImmediate(IrOp.And, stack, -Limits.StackAlignment, false);
        if (layout.OutgoingBytes != 0)
        {
            assembler.ArithmeticImmediate(IrOp.Subtract, stack, layout.OutgoingBytes, false);
            actions.Add(new(code.Position, FrameActionKind.Allocate, Limits.NoIndex, layout.OutgoingBytes, 0));
        }
        int prologueBytes = code.Position;
        assembler.Load(layout.Context, frame, checked(sizeof(uint) * 2), sizeof(uint), false, false);
        assembler.Load(layout.State, layout.Context, ContextOffsets.State, sizeof(uint), false, false);
        assembler.Load(layout.Spills, layout.Context, ContextOffsets.Spills, sizeof(uint), false, false);
        if (layout.GuestFloatingEnvironment)
        {
            assembler.FloatingControl(false, layout.Context, ContextOffsets.HostMxcsr);
            assembler.FloatingControl(true, layout.Context, ContextOffsets.GuestMxcsr);
        }
        int epilogue = code.Label();
        assembler.LoadAddress(IntelRegisters.Accumulator, epilogue);
        assembler.Store(IntelRegisters.Accumulator, layout.Context,
            ContextOffsets.ReturnAddress, sizeof(uint));
        assembler.Load(IntelRegisters.Accumulator, layout.Context,
            ContextOffsets.DispatchAddress, sizeof(uint), false, false);
        assembler.JumpRegister(IntelRegisters.Accumulator);

        code.Bind(epilogue);
        int epilogueOffset = code.Position;
        if (layout.GuestFloatingEnvironment)
        {
            assembler.FloatingControl(false, layout.Context, ContextOffsets.GuestMxcsr);
            assembler.FloatingControl(true, layout.Context, ContextOffsets.HostMxcsr);
        }
        int saved = 0;
        foreach (int register in layout.Abi.SavedGeneral)
        {
            if (register == frame) continue;
            saved = checked(saved + sizeof(uint));
            assembler.Load(register, frame, -saved, sizeof(uint), false, false);
            epilogueActions.Add(new(code.Position, FrameActionKind.RestoreGeneral, register, sizeof(uint), 0));
        }
        assembler.Move(stack, frame, false);
        epilogueActions.Add(new(code.Position, FrameActionKind.SetStackFromFrame,
            stack, 0, checked(sizeof(uint) * 2)));
        assembler.Pop(frame);
        epilogueActions.Add(new(code.Position, FrameActionKind.PopGeneral, frame, sizeof(uint), 0));
        assembler.Return();
        return new NativeImage(layout, code.Position, prologueBytes, epilogueOffset,
            checked(saved + sizeof(uint) + Limits.StackAlignment - 1 + layout.OutgoingBytes),
            actions.ToArray(), address => code.Finish(address), epilogueActions.ToArray());
    }

    internal static NativeImage EmitX86Missing(HostLayout layout, NativeImage entry)
    {
        if (layout.Target.Architecture != HostArchitecture.X86 || entry.Layout != layout.Key)
            throw Errors.Create(ErrorCode.Layout);
        var assembler = new IntelAssembler(false);
        assembler.MoveImmediate(IntelRegisters.Accumulator, (uint)ExitReason.CodeMissing, false);
        assembler.Store(IntelRegisters.Accumulator, layout.Context, ContextOffsets.Reason, sizeof(uint));
        assembler.Load(IntelRegisters.Accumulator, layout.Context, ContextOffsets.ReturnAddress, sizeof(uint), false, false);
        assembler.JumpRegister(IntelRegisters.Accumulator);
        FrameAction[] frame = entry.Frame.ToArray();
        for (int i = 0; i < frame.Length; i++) frame[i] = frame[i] with { CodeOffset = 0 };
        return new NativeImage(layout, assembler.Code.Position, 0, Limits.NoIndex,
            entry.StackBytes, frame, address => assembler.Code.Finish(address));
    }
}
