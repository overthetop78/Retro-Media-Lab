namespace RetroMediaLab.Chips.Common.Dynarec;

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
