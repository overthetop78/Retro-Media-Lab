namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private void EmitArguments(ReadOnlySpan<Location> arguments)
        {
            for (int index = 0; index < arguments.Length; index++)
            {
                Location argument = arguments[index];
                int offset = checked(index * AllocationConstants.SlotBytes);
                if (argument.IsVector)
                {
                    int value = ReadVector(argument, VectorScratch);
                    LoadGeneral(Context, FrameOffsets.Arguments, StateScratch, IntPtr.Size);
                    StoreGeneral(Arm64.Register.Zero, StateScratch, offset, sizeof(ulong));
                    StoreGeneral(Arm64.Register.Zero, StateScratch, checked(offset + sizeof(ulong)), sizeof(ulong));
                    StoreVector(value, StateScratch, offset, argument.Type);
                }
                else
                {
                    Arm64.Register value = ReadGeneral(argument, Arm64.Register.X0);
                    LoadGeneral(Context, FrameOffsets.Arguments, StateScratch, IntPtr.Size);
                    StoreGeneral(value, StateScratch, offset, sizeof(ulong));
                    StoreGeneral(Arm64.Register.Zero, StateScratch, checked(offset + sizeof(ulong)), sizeof(ulong));
                }
            }
            StoreFrame32(FrameOffsets.ArgumentCount, checked((uint)arguments.Length));
        }

        private void EmitCallRegisterSaves(ReadOnlySpan<Location> values, bool restore)
        {
            foreach (Location value in values)
            {
                if (!SaveAcrossCallback(_identity.Target.Abi, value))
                    continue;
                if (value.IsVector)
                {
                    if (restore) LoadVector(Homes, value.HomeOffset, value.Register, value.Type);
                    else StoreVector(value.Register, Homes, value.HomeOffset, value.Type);
                }
                else
                {
                    if (restore) LoadGeneral(Homes, value.HomeOffset, (Arm64.Register)value.Register, Bytes(value.Type));
                    else StoreGeneral((Arm64.Register)value.Register, Homes, value.HomeOffset, Bytes(value.Type));
                }
            }
        }

        private void EmitFloatingTransition(bool toHost)
        {
            if (toHost && _identity.Options.GuestFloatingEnvironment)
            {
                _emitter.ReadFpcr(Arm64.Register.X2);
                StoreGeneral(Arm64.Register.X2, Context, FrameOffsets.GuestFpcr, sizeof(ulong));
                _emitter.ReadFpsr(Arm64.Register.X2);
                StoreGeneral(Arm64.Register.X2, Context, FrameOffsets.GuestFpsr, sizeof(ulong));
            }
            LoadGeneral(Context, toHost ? FrameOffsets.HostFpcr : FrameOffsets.GuestFpcr,
                Arm64.Register.X2, sizeof(ulong));
            _emitter.WriteFpcr(Arm64.Register.X2);
            LoadGeneral(Context, toHost ? FrameOffsets.HostFpsr : FrameOffsets.GuestFpsr,
                Arm64.Register.X2, sizeof(ulong));
            _emitter.WriteFpsr(Arm64.Register.X2);
        }

        private void EmitNativeCallback(int slot, ReadOnlySpan<Location> acrossCall, uint cycleOffset)
        {
            if ((uint)slot >= CallbackSlots.Count)
                throw new ArgumentOutOfRangeException(nameof(slot));
            EmitCallRegisterSaves(acrossCall, restore: false);
            if (_identity.Options.ParameterizedPc)
            {
                LoadGeneral(Context, FrameOffsets.Pc, Arm64.Register.X2, sizeof(ulong));
                StoreGeneral(Arm64.Register.X2, Context, FrameOffsets.CheckpointPc, sizeof(ulong));
            }
            else
                StoreFrame64(FrameOffsets.CheckpointPc, _checkpointPc);
            StoreFrame32(FrameOffsets.CallbackCycles, checked(_checkpointCycles + cycleOffset));
            StoreFrame32(FrameOffsets.CallbackLimit, _callbackLimits[_instructionIndex]);
            if (_identity.Options.GuestFloatingEnvironment)
                EmitFloatingTransition(toHost: true);
            _emitter.Move(Context, Arm64.Register.X0);
            LoadGeneral(Context, FrameOffsets.Arguments, Arm64.Register.X1, IntPtr.Size);
            LoadGeneral(Context, FrameOffsets.HelperTable, AddressScratch, IntPtr.Size);
            _emitter.Load(AddressScratch, checked(slot * IntPtr.Size), AddressScratch, IntPtr.Size);
            _emitter.CallRegister(AddressScratch);
            if (_identity.Options.GuestFloatingEnvironment)
                EmitFloatingTransition(toHost: false);
            EmitCallRegisterSaves(acrossCall, restore: true);
            _emitter.Compare(Arm64.Register.X0, Arm64.Register.Zero, wide: false);
            var success = _emitter.CreateLabel();
            _emitter.Jump(success, Arm64.Condition.Equal);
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
                LoadVector(Context, FrameOffsets.Result, destination, result.Type);
                WriteVector(result, destination);
            }
            else
            {
                Arm64.Register destination = result.Kind == LocationKind.Register
                    ? (Arm64.Register)result.Register : Arm64.Register.X0;
                LoadGeneral(Context, FrameOffsets.Result, destination, Bytes(result.Type));
                WriteGeneral(result, destination);
            }
        }

        private void EmitUserCall(Instruction node, InstructionAllocation allocation)
        {
            CallSite call = _block.Calls[node.Auxiliary];
            if (_identity.Options.TrackHelperStateWrites)
                StoreFrame32(FrameOffsets.AccessId, (uint)(_helperStateDirty[_instructionIndex]
                    ? HelperStateSynchronization.Dirty : HelperStateSynchronization.Clean));
            EmitArguments(allocation.Inputs);
            StoreFrame32(FrameOffsets.HelperId, checked((uint)call.Helper));
            EmitNativeCallback(CallbackSlots.Invoke, allocation.AcrossCall, checked((uint)node.Immediate));
            EmitCallbackValue(allocation.Result);
        }
    }
}
