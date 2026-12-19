namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal static Native.MachineImage BuildArm64Entry(Native.Target target)
    {
        ValidateExecutionTarget(target);
        if (target.Architecture != Native.Architecture.Arm64)
            throw new ArgumentException(Native.AbiErrors.Platform);
        Native.EntryLayout layout = Native.EntryLayout.For(target);
        var emitter = new Arm64.Emitter();
        var actions = new List<Native.FrameAction>();
        Arm64.Register context = (Arm64.Register)layout.ContextRegister;
        Arm64.Register homes = (Arm64.Register)layout.ScratchRegister;

        emitter.PushPair((Arm64.Register)layout.GeneralRegisters[0],
            (Arm64.Register)layout.GeneralRegisters[1], Arm64.FrameEncoding.SaveAreaBytes);
        Allocate(Arm64.FrameEncoding.SaveAreaBytes);
        Save(layout.GeneralRegisters[0], false);
        Save(layout.GeneralRegisters[1], false);
        for (int index = 2; index < layout.GeneralRegisters.Length; index += 2)
        {
            emitter.StorePair((Arm64.Register)layout.GeneralRegisters[index],
                (Arm64.Register)layout.GeneralRegisters[index + 1], Arm64.Register.Sp,
                checked(index * sizeof(ulong)));
            Save(layout.GeneralRegisters[index], false);
            Save(layout.GeneralRegisters[index + 1], false);
        }
        for (int index = 0; index < layout.VectorRegisters.Length; index += 2)
        {
            emitter.StoreDoublePair(layout.VectorRegisters[index], layout.VectorRegisters[index + 1],
                Arm64.Register.Sp, checked(Arm64.FrameEncoding.IntegerSaveBytes + index * sizeof(ulong)));
            Save(layout.VectorRegisters[index], true);
            Save(layout.VectorRegisters[index + 1], true);
        }
        emitter.PushPair(Arm64.Register.X29, Arm64.Register.X30, Arm64.FrameEncoding.FramePointerBytes);
        Allocate(Arm64.FrameEncoding.FramePointerBytes);
        Save((int)Arm64.Register.X29, false);
        Save((int)Arm64.Register.X30, false);
        emitter.AddImmediate(Arm64.Register.Sp, 0, Arm64.Register.X29);
        actions.Add(new(emitter.Position, Native.FrameActionKind.SetFramePointer,
            (int)Arm64.Register.X29, 0, 0));
        int prologBytes = emitter.Position;

        emitter.Move(Arm64.Register.X0, context);
        emitter.Load(context, FrameOffsets.Homes, homes);
        emitter.ReadFpcr(Arm64.Register.X16);
        emitter.Store(Arm64.Register.X16, context, FrameOffsets.HostFpcr);
        emitter.ReadFpsr(Arm64.Register.X16);
        emitter.Store(Arm64.Register.X16, context, FrameOffsets.HostFpsr);
        emitter.Load(context, FrameOffsets.SkipGuestFloatingEnvironment, Arm64.Register.X16);
        emitter.Compare(Arm64.Register.X16, Arm64.Register.Zero);
        var skipLoad = emitter.CreateLabel();
        emitter.Jump(skipLoad, Arm64.Condition.NotEqual);
        emitter.Load(context, FrameOffsets.GuestFpcr, Arm64.Register.X16);
        emitter.WriteFpcr(Arm64.Register.X16);
        emitter.Load(context, FrameOffsets.GuestFpsr, Arm64.Register.X16);
        emitter.WriteFpsr(Arm64.Register.X16);
        emitter.Mark(skipLoad);
        int returnFixup = emitter.ReserveAddress(Arm64.Register.X16);
        emitter.Store(Arm64.Register.X16, context, FrameOffsets.ReturnAddress);
        emitter.Load(context, FrameOffsets.Entry, Arm64.Register.X16);
        emitter.JumpRegister(Arm64.Register.X16);

        int returnOffset = emitter.Position;
        emitter.Load(context, FrameOffsets.SkipGuestFloatingEnvironment, Arm64.Register.X16);
        emitter.Compare(Arm64.Register.X16, Arm64.Register.Zero);
        var skipStore = emitter.CreateLabel();
        emitter.Jump(skipStore, Arm64.Condition.NotEqual);
        emitter.ReadFpcr(Arm64.Register.X16);
        emitter.Store(Arm64.Register.X16, context, FrameOffsets.GuestFpcr);
        emitter.ReadFpsr(Arm64.Register.X16);
        emitter.Store(Arm64.Register.X16, context, FrameOffsets.GuestFpsr);
        emitter.Mark(skipStore);
        emitter.Load(context, FrameOffsets.HostFpcr, Arm64.Register.X16);
        emitter.WriteFpcr(Arm64.Register.X16);
        emitter.Load(context, FrameOffsets.HostFpsr, Arm64.Register.X16);
        emitter.WriteFpsr(Arm64.Register.X16);

        emitter.PopPair(Arm64.Register.X29, Arm64.Register.X30, Arm64.FrameEncoding.FramePointerBytes);
        Restore((int)Arm64.Register.X29, false);
        Restore((int)Arm64.Register.X30, false);
        Release(Arm64.FrameEncoding.FramePointerBytes);
        for (int index = layout.VectorRegisters.Length - 2; index >= 0; index -= 2)
        {
            emitter.LoadDoublePair(Arm64.Register.Sp,
                checked(Arm64.FrameEncoding.IntegerSaveBytes + index * sizeof(ulong)),
                layout.VectorRegisters[index], layout.VectorRegisters[index + 1]);
            Restore(layout.VectorRegisters[index], true);
            Restore(layout.VectorRegisters[index + 1], true);
        }
        for (int index = layout.GeneralRegisters.Length - 2; index >= 2; index -= 2)
        {
            emitter.LoadPair(Arm64.Register.Sp, checked(index * sizeof(ulong)),
                (Arm64.Register)layout.GeneralRegisters[index],
                (Arm64.Register)layout.GeneralRegisters[index + 1]);
            Restore(layout.GeneralRegisters[index], false);
            Restore(layout.GeneralRegisters[index + 1], false);
        }
        emitter.PopPair((Arm64.Register)layout.GeneralRegisters[0],
            (Arm64.Register)layout.GeneralRegisters[1], Arm64.FrameEncoding.SaveAreaBytes);
        Restore(layout.GeneralRegisters[0], false);
        Restore(layout.GeneralRegisters[1], false);
        Release(Arm64.FrameEncoding.SaveAreaBytes);
        emitter.Return();

        byte[] bytes = emitter.ToArray();
        var unwind = new Native.UnwindDefinition(
            layout, Native.CodeShape.Entry, bytes.Length, prologBytes, actions.ToArray());
        Native.Relocation[] fixups =
        [
            new(returnFixup, Native.RelocationKind.Arm64Move64, returnOffset, 0)
        ];
        return new Native.MachineImage(target, bytes, 0, fixups, unwind);

        void Allocate(int bytes)
            => actions.Add(new(emitter.Position, Native.FrameActionKind.AllocateStack,
                (int)Arm64.Register.Sp, bytes, 0));

        void Release(int bytes)
            => actions.Add(new(emitter.Position, Native.FrameActionKind.ReleaseStack,
                (int)Arm64.Register.Sp, bytes, 0));

        void Save(int register, bool vector)
        {
            Native.SavedRegister saved = layout.Saved.Single(s => s.Register == register && s.Vector == vector);
            actions.Add(new(emitter.Position,
                vector ? Native.FrameActionKind.SaveVector : Native.FrameActionKind.SaveGeneral,
                register, saved.Bytes, saved.CfaOffset));
        }

        void Restore(int register, bool vector)
        {
            Native.SavedRegister saved = layout.Saved.Single(s => s.Register == register && s.Vector == vector);
            actions.Add(new(emitter.Position,
                vector ? Native.FrameActionKind.RestoreVector : Native.FrameActionKind.RestoreGeneral,
                register, saved.Bytes, saved.CfaOffset));
        }
    }
}
