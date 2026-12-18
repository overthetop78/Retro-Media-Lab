namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static Native.MachineImage BuildX86Entry(Native.Target target)
    {
        ValidateExecutionTarget(target);
        if (target.Architecture != Native.Architecture.X86 ||
            target.Convention is not (Native.CallingConvention.WindowsX86Cdecl or
                Native.CallingConvention.LinuxX86Cdecl))
            throw new ArgumentException(Native.AbiErrors.Platform);
        Native.EntryLayout layout = Native.EntryLayout.For(target);
        var emitter = new X86.Emitter();
        var actions = new List<Native.FrameAction>();
        X86.Register context = (X86.Register)layout.ContextRegister;
        X86.Register homes = (X86.Register)layout.ScratchRegister;

        foreach (int register in layout.GeneralRegisters)
        {
            emitter.Push((X86.Register)register);
            Native.SavedRegister saved = layout.Saved.Single(s => s.Register == register && !s.Vector);
            actions.Add(new(emitter.Position, Native.FrameActionKind.PushGeneral,
                register, sizeof(uint), saved.CfaOffset));
        }
        if (layout.StackBytes != 0)
        {
            emitter.AllocateStack(layout.StackBytes);
            actions.Add(new(emitter.Position, Native.FrameActionKind.AllocateStack,
                (int)X86.Register.Esp, layout.StackBytes, 0));
        }
        int prologBytes = emitter.Position;
        emitter.Load(X86.Register.Esp, layout.FrameBytes, context);
        emitter.Load(context, FrameOffsets.Homes, homes);
        emitter.StoreMxcsr(context, FrameOffsets.HostMxcsr);
        emitter.LoadMxcsr(context, FrameOffsets.GuestMxcsr);
        int returnFixup = emitter.ReserveAddress(X86.Register.Eax);
        emitter.Store(X86.Register.Eax, context, FrameOffsets.ReturnAddress);
        emitter.Load(context, FrameOffsets.Entry, X86.Register.Eax);
        emitter.JumpRegister(X86.Register.Eax);

        int returnOffset = emitter.Position;
        emitter.StoreMxcsr(context, FrameOffsets.GuestMxcsr);
        emitter.LoadMxcsr(context, FrameOffsets.HostMxcsr);
        if (layout.StackBytes != 0)
        {
            emitter.ReleaseStack(layout.StackBytes);
            actions.Add(new(emitter.Position, Native.FrameActionKind.ReleaseStack,
                (int)X86.Register.Esp, layout.StackBytes, 0));
        }
        for (int index = layout.GeneralRegisters.Length - 1; index >= 0; index--)
        {
            int register = layout.GeneralRegisters[index];
            emitter.Pop((X86.Register)register);
            Native.SavedRegister saved = layout.Saved.Single(s => s.Register == register && !s.Vector);
            actions.Add(new(emitter.Position, Native.FrameActionKind.PopGeneral,
                register, sizeof(uint), saved.CfaOffset));
        }
        emitter.Return();
        byte[] bytes = emitter.ToArray();
        var unwind = new Native.UnwindDefinition(
            layout, Native.CodeShape.Entry, bytes.Length, prologBytes, actions.ToArray());
        Native.Relocation[] fixups =
        [
            new(returnFixup, Native.RelocationKind.Absolute32, returnOffset, 0)
        ];
        return new Native.MachineImage(target, bytes, 0, fixups, unwind);
    }
}
