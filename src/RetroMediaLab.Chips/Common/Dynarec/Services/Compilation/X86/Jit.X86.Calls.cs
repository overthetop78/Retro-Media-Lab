namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private void EmitArguments(ReadOnlySpan<Location> arguments)
        {
            for (int index = 0; index < arguments.Length; index++)
            {
                Location argument = arguments[index];
                int offset = checked(index * AllocationConstants.SlotBytes);
                int used;
                if (argument.IsVector)
                {
                    int value = ReadVector(argument, VectorScratch);
                    _emitter.Load(Context, FrameOffsets.Arguments, X86.Register.Ecx);
                    StoreVector(argument.Type, value, X86.Register.Ecx, offset);
                    used = argument.Type switch
                    {
                        IrType.F32 => sizeof(uint),
                        IrType.F64 => sizeof(ulong),
                        IrType.V128 => AllocationConstants.SlotBytes,
                        _ => throw new ArgumentException(IrErrors.Type)
                    };
                }
                else if (argument.Type == IrType.I64)
                {
                    ReadPair(argument);
                    _emitter.Load(Context, FrameOffsets.Arguments, X86.Register.Ecx);
                    _emitter.Store(X86.Register.Eax, X86.Register.Ecx, offset);
                    _emitter.Store(X86.Register.Edx, X86.Register.Ecx, offset + sizeof(uint));
                    used = sizeof(ulong);
                }
                else
                {
                    X86.Register value = ReadWord(argument, high: false, X86.Register.Eax);
                    _emitter.Load(Context, FrameOffsets.Arguments, X86.Register.Ecx);
                    _emitter.Store(value, X86.Register.Ecx, offset);
                    used = sizeof(uint);
                }
                for (int padding = used; padding < AllocationConstants.SlotBytes; padding += sizeof(uint))
                    StoreConstantWord(X86.Register.Ecx, checked(offset + padding), 0);
            }
            StoreConstantWord(Context, FrameOffsets.ArgumentCount, checked((uint)arguments.Length));
        }

        private void EmitCallRegisterSaves(ReadOnlySpan<Location> values, bool restore)
        {
            foreach (Location value in values)
            {
                if (!SaveAcrossCallback(_identity.Target.Abi, value))
                    continue;
                if (value.IsVector)
                {
                    if (restore) LoadVector(value.Type, Homes, value.HomeOffset, value.Register);
                    else StoreVector(value.Type, value.Register, Homes, value.HomeOffset);
                }
                else
                {
                    if (restore) _emitter.Load(Homes, value.HomeOffset, (X86.Register)value.Register);
                    else _emitter.Store((X86.Register)value.Register, Homes, value.HomeOffset);
                    if (value.Type == IrType.I64)
                    {
                        if (restore) _emitter.Load(Homes, value.HomeOffset + sizeof(uint), (X86.Register)value.HighRegister);
                        else _emitter.Store((X86.Register)value.HighRegister, Homes, value.HomeOffset + sizeof(uint));
                    }
                }
            }
        }

        private void EmitNativeCallback(int slot, ReadOnlySpan<Location> acrossCall, uint cycleOffset)
        {
            if ((uint)slot >= CallbackSlots.Count)
                throw new ArgumentOutOfRangeException(nameof(slot));
            EmitCallRegisterSaves(acrossCall, restore: false);
            if (_identity.Options.ParameterizedPc)
            {
                _emitter.Load(Context, FrameOffsets.Pc, X86.Register.Eax);
                _emitter.Store(X86.Register.Eax, Context, FrameOffsets.CheckpointPc);
                _emitter.Load(Context, FrameOffsets.Pc + sizeof(uint), X86.Register.Eax);
                _emitter.Store(X86.Register.Eax, Context, FrameOffsets.CheckpointPc + sizeof(uint));
            }
            else
                StoreFrame64(FrameOffsets.CheckpointPc, _checkpointPc);
            StoreConstantWord(Context, FrameOffsets.CallbackCycles, checked(_checkpointCycles + cycleOffset));
            StoreConstantWord(Context, FrameOffsets.CallbackLimit, _callbackLimits[_instructionIndex]);
            if (_identity.Options.GuestFloatingEnvironment)
            {
                _emitter.StoreMxcsr(Context, FrameOffsets.GuestMxcsr);
                _emitter.LoadMxcsr(Context, FrameOffsets.HostMxcsr);
            }
            _emitter.Store(Context, X86.Register.Esp, 0);
            _emitter.Load(Context, FrameOffsets.Arguments, X86.Register.Eax);
            _emitter.Store(X86.Register.Eax, X86.Register.Esp, IntPtr.Size);
            _emitter.Load(Context, FrameOffsets.HelperTable, X86.Register.Ecx);
            _emitter.Load(X86.Register.Ecx, checked(slot * IntPtr.Size), X86.Register.Ecx);
            _emitter.CallRegister(X86.Register.Ecx);
            if (_identity.Options.GuestFloatingEnvironment)
                _emitter.LoadMxcsr(Context, FrameOffsets.GuestMxcsr);
            EmitCallRegisterSaves(acrossCall, restore: true);
            _emitter.Test(X86.Register.Eax, X86.Register.Eax);
            var success = _emitter.CreateLabel();
            _emitter.Jump(success, X86.Condition.Zero);
            EmitFaultExit();
            _emitter.Mark(success);
            _canRequestDeferred = true;
        }

        private void EmitCallbackValue(Location result)
        {
            if (result.Kind == LocationKind.Discard)
                return;
            if (result.IsVector)
            {
                int destination = result.Kind == LocationKind.Register ? result.Register : VectorScratch;
                LoadVector(result.Type, Context, FrameOffsets.Result, destination);
                WriteVector(result, destination);
            }
            else if (result.Type == IrType.I64)
            {
                _emitter.Load(Context, FrameOffsets.Result, X86.Register.Eax);
                _emitter.Load(Context, FrameOffsets.Result + sizeof(uint), X86.Register.Edx);
                WritePair(result);
            }
            else
            {
                _emitter.Load(Context, FrameOffsets.Result, X86.Register.Eax);
                WriteWord(result, X86.Register.Eax);
            }
        }
        private void EmitUserCall(Instruction node, InstructionAllocation allocation)
        {
            CallSite call = _block.Calls[node.Auxiliary];
            if (_identity.Options.TrackHelperStateWrites)
                StoreConstantWord(Context, FrameOffsets.AccessId, (uint)(_helperStateDirty[_instructionIndex]
                    ? HelperStateSynchronization.Dirty : HelperStateSynchronization.Clean));
            EmitArguments(allocation.Inputs);
            StoreConstantWord(Context, FrameOffsets.HelperId, checked((uint)call.Helper));
            EmitNativeCallback(CallbackSlots.Invoke, allocation.AcrossCall, checked((uint)node.Immediate));
            EmitCallbackValue(allocation.Result);
        }
    }
}
