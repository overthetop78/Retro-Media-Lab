namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static Native.MachineImage BuildX64Entry(Native.Target target)
        => BuildX64Entry(target, compactEntry: false);

    internal static Native.MachineImage BuildX64Entry(Native.Target target, bool compactEntry)
    {
        ValidateExecutionTarget(target);
        if (target.Architecture != Native.Architecture.X64)
            throw new ArgumentException(Native.AbiErrors.Platform);
        Native.EntryLayout layout = Native.EntryLayout.For(target, compactEntry);
        var emitter = new X64.Emitter();
        var actions = new List<Native.FrameAction>();
        bool windows = target.Convention == Native.CallingConvention.WindowsX64;
        X64.Register context = (X64.Register)layout.ContextRegister;
        X64.Register homes = (X64.Register)layout.ScratchRegister;

        foreach (int register in layout.GeneralRegisters)
        {
            emitter.Push((X64.Register)register);
            Native.SavedRegister saved = Saved(register, false);
            actions.Add(new(emitter.Position, Native.FrameActionKind.PushGeneral,
                register, sizeof(ulong), saved.CfaOffset));
        }
        if (layout.StackBytes != 0)
        {
            emitter.AllocateStack(layout.StackBytes);
            actions.Add(new(emitter.Position, Native.FrameActionKind.AllocateStack,
                (int)X64.Register.Rsp, layout.StackBytes, 0));
        }
        for (int index = 0; index < layout.VectorRegisters.Length; index++)
        {
            int register = layout.VectorRegisters[index];
            emitter.StoreVector128(register, X64.Register.Rsp,
                checked(target.Abi.ShadowBytes + index * AllocationConstants.SlotBytes));
            actions.Add(new(emitter.Position, Native.FrameActionKind.SaveVector,
                register, AllocationConstants.SlotBytes, Saved(register, true).CfaOffset));
        }
        int prologBytes = emitter.Position;

        emitter.Move(windows ? X64.Register.Rcx : X64.Register.Rdi, context, X64.Width.Qword);
        emitter.Load(context, FrameOffsets.Homes, homes, X64.Width.Qword);
        emitter.StoreMxcsr(context, FrameOffsets.HostMxcsr);
        emitter.Load(context, FrameOffsets.SkipGuestFloatingEnvironment, X64.Register.Rax, X64.Width.Dword);
        emitter.Test(X64.Register.Rax, X64.Register.Rax, X64.Width.Dword);
        int skipLoad = emitter.ReserveJump(X64.Condition.NotZero);
        emitter.LoadMxcsr(context, FrameOffsets.GuestMxcsr);
        emitter.PatchJump(skipLoad, emitter.Position);
        int returnFixup = emitter.ReserveAddress(X64.Register.Rax);
        emitter.Store(X64.Register.Rax, context, FrameOffsets.ReturnAddress, X64.Width.Qword);
        emitter.Load(context, FrameOffsets.Entry, X64.Register.Rax, X64.Width.Qword);
        emitter.JumpRegister(X64.Register.Rax);

        int returnOffset = emitter.Position;
        emitter.Load(context, FrameOffsets.SkipGuestFloatingEnvironment, X64.Register.Rax, X64.Width.Dword);
        emitter.Test(X64.Register.Rax, X64.Register.Rax, X64.Width.Dword);
        int skipStore = emitter.ReserveJump(X64.Condition.NotZero);
        emitter.StoreMxcsr(context, FrameOffsets.GuestMxcsr);
        emitter.PatchJump(skipStore, emitter.Position);
        emitter.LoadMxcsr(context, FrameOffsets.HostMxcsr);
        for (int index = layout.VectorRegisters.Length - 1; index >= 0; index--)
        {
            int register = layout.VectorRegisters[index];
            emitter.LoadVector128(X64.Register.Rsp,
                checked(target.Abi.ShadowBytes + index * AllocationConstants.SlotBytes), register);
            actions.Add(new(emitter.Position, Native.FrameActionKind.RestoreVector,
                register, AllocationConstants.SlotBytes, Saved(register, true).CfaOffset));
        }
        if (layout.StackBytes != 0)
        {
            emitter.ReleaseStack(layout.StackBytes);
            actions.Add(new(emitter.Position, Native.FrameActionKind.ReleaseStack,
                (int)X64.Register.Rsp, layout.StackBytes, 0));
        }
        for (int index = layout.GeneralRegisters.Length - 1; index >= 0; index--)
        {
            int register = layout.GeneralRegisters[index];
            emitter.Pop((X64.Register)register);
            actions.Add(new(emitter.Position, Native.FrameActionKind.PopGeneral,
                register, sizeof(ulong), Saved(register, false).CfaOffset));
        }
        emitter.Return();

        byte[] bytes = emitter.ToArray();
        var unwind = new Native.UnwindDefinition(
            layout, Native.CodeShape.Entry, bytes.Length, prologBytes, actions.ToArray());
        Native.Relocation[] fixups =
        [
            new(returnFixup, Native.RelocationKind.Absolute64, returnOffset, 0)
        ];
        return new Native.MachineImage(target, bytes, 0, fixups, unwind);

        Native.SavedRegister Saved(int register, bool vector)
            => layout.Saved.Single(s => s.Register == register && s.Vector == vector);
    }
}
