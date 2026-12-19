namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private ulong _checkpointPc;
        private uint _checkpointCycles;
        private bool _canRequestDeferred;

        private void EmitUserCall(Instruction node, InstructionAllocation allocation)
        {
            CallSite call = _block.Calls[node.Auxiliary];
            if (_identity.Options.TrackHelperStateWrites)
                _emitter.StoreImmediate(_helperStateDirty[_instructionIndex]
                    ? HelperStateSynchronization.Dirty : HelperStateSynchronization.Clean,
                    Context, FrameOffsets.AccessId, X64.Width.Dword);
            EmitArguments(allocation.Inputs);
            _emitter.StoreImmediate(call.Helper, Context, FrameOffsets.HelperId, X64.Width.Dword);
            EmitNativeCallback(CallbackSlots.Invoke, allocation.AcrossCall, checked((uint)node.Immediate));
            EmitCallbackValue(allocation.Result);
        }

        private void EmitNativeCallback(int slot, ReadOnlySpan<Location> acrossCall, uint cycleOffset)
        {
            if ((uint)slot >= CallbackSlots.Count)
                throw new ArgumentOutOfRangeException(nameof(slot));
            EmitCallRegisterSaves(acrossCall, restore: false);
            if (_identity.Options.ParameterizedPc)
            {
                _emitter.Load(Context, FrameOffsets.Pc, AddressScratch, X64.Width.Qword);
                _emitter.Store(AddressScratch, Context, FrameOffsets.CheckpointPc, X64.Width.Qword);
            }
            else
                StoreFrame64(FrameOffsets.CheckpointPc, _checkpointPc);
            _emitter.StoreImmediate(unchecked((int)checked(_checkpointCycles + cycleOffset)), Context,
                FrameOffsets.CallbackCycles, X64.Width.Dword);
            _emitter.StoreImmediate(unchecked((int)_callbackLimits[_instructionIndex]), Context,
                FrameOffsets.CallbackLimit, X64.Width.Dword);
            if (_identity.Options.GuestFloatingEnvironment)
            {
                _emitter.StoreMxcsr(Context, FrameOffsets.GuestMxcsr);
                _emitter.LoadMxcsr(Context, FrameOffsets.HostMxcsr);
            }

            bool windows = _identity.Target.Convention == Native.CallingConvention.WindowsX64;
            X64.Register first = windows ? X64.Register.Rcx : X64.Register.Rdi;
            X64.Register second = windows ? X64.Register.Rdx : X64.Register.Rsi;
            _emitter.Move(Context, first, X64.Width.Qword);
            _emitter.Load(Context, FrameOffsets.Arguments, second, X64.Width.Qword);
            _emitter.Load(Context, FrameOffsets.HelperTable, AddressScratch, X64.Width.Qword);
            _emitter.CallMemory(AddressScratch, checked(slot * sizeof(ulong)));
            if (_identity.Options.GuestFloatingEnvironment)
                _emitter.LoadMxcsr(Context, FrameOffsets.GuestMxcsr);
            EmitCallRegisterSaves(acrossCall, restore: true);

            _emitter.Test(X64.Register.Rax, X64.Register.Rax, X64.Width.Dword);
            int success = _emitter.ReserveJump(X64.Condition.Zero);
            EmitFaultExit();
            _emitter.PatchJump(success, _emitter.Position);
            _canRequestDeferred = true;
        }

        private void StoreFrame64(int offset, ulong value)
        {
            _emitter.MoveImmediate(unchecked((long)value), X64.Register.Rax, X64.Width.Qword);
            _emitter.Store(X64.Register.Rax, Context, offset, X64.Width.Qword);
        }
    }
}

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private void EmitArguments(ReadOnlySpan<Location> arguments)
        {
            for (int index = 0; index < arguments.Length; index++)
                EmitArgument(index, arguments[index]);
            _emitter.StoreImmediate(arguments.Length, Context,
                FrameOffsets.ArgumentCount, X64.Width.Dword);
        }

        private void EmitArgument(int index, Location argument)
        {
            int offset = checked(index * AllocationConstants.SlotBytes);
            if (Integer(argument.Type))
            {
                X64.Register value = ReadGeneral(argument, X64.Register.Rax);
                _emitter.Load(Context, FrameOffsets.Arguments, AddressScratch, X64.Width.Qword);
                _emitter.Store(value, AddressScratch, offset, X64.Width.Qword);
                _emitter.StoreImmediate(0, AddressScratch,
                    checked(offset + sizeof(ulong)), X64.Width.Qword);
                return;
            }

            int vector = ReadVector(argument, VectorScratch);
            _emitter.Load(Context, FrameOffsets.Arguments, AddressScratch, X64.Width.Qword);
            if (argument.Type != IrType.V128)
            {
                _emitter.StoreImmediate(0, AddressScratch, offset, X64.Width.Qword);
                _emitter.StoreImmediate(0, AddressScratch,
                    checked(offset + sizeof(ulong)), X64.Width.Qword);
            }
            StoreVector(argument.Type, vector, AddressScratch, offset);
        }

        private void EmitCallRegisterSaves(ReadOnlySpan<Location> live, bool restore)
        {
            foreach (Location value in live)
            {
                if (!SaveAcrossCallback(_identity.Target.Abi, value))
                    continue;
                if (value.IsVector)
                {
                    if (restore)
                        LoadVector(value.Type, Homes, value.HomeOffset, value.Register);
                    else
                        StoreVector(value.Type, value.Register, Homes, value.HomeOffset);
                }
                else
                {
                    if (restore)
                        _emitter.Load(Homes, value.HomeOffset, (X64.Register)value.Register, Width(value.Type));
                    else
                        _emitter.Store((X64.Register)value.Register, Homes, value.HomeOffset, Width(value.Type));
                }
            }
        }

        private void EmitCallbackValue(Location result)
        {
            if (result.Kind == LocationKind.Discard)
                return;
            if (Integer(result.Type))
            {
                _emitter.Load(Context, FrameOffsets.Result, X64.Register.Rax, Width(result.Type));
                WriteGeneral(result, X64.Register.Rax);
            }
            else
            {
                LoadVector(result.Type, Context, FrameOffsets.Result, VectorScratch);
                WriteVector(result, VectorScratch);
            }
        }
    }
}
