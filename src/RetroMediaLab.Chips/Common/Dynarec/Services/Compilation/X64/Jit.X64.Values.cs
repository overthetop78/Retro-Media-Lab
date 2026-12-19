namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class X64BlockCompiler
    {
        private const X64.Register Context = X64.Register.R15;
        private const X64.Register Homes = X64.Register.R14;
        private const X64.Register AddressScratch = X64.Register.R11;
        private const int VectorScratch = 0;
        private const int SecondVectorScratch = 1;
        private readonly CodeIdentity _identity;
        private readonly IrBlock _block;
        private readonly RegisterPlan _plan;
        private readonly bool _hasCallbacks;
        private readonly bool[] _helperStateDirty;
        private readonly uint[] _callbackLimits;
        private int _instructionIndex;
        private readonly X64.Emitter _emitter = new();
        private readonly List<Native.Relocation> _fixups = [];

        internal X64BlockCompiler(CodeIdentity identity)
        {
            ValidateExecutionTarget(identity.Target);
            if (identity.Target.Architecture != Native.Architecture.X64)
                throw new ArgumentException(Native.AbiErrors.Platform);
            _identity = identity;
            IrBlock block = identity.ReadCompilationBlock();
            _block = identity.Options.Optimize
                ? Optimize(block, identity.Options.ForwardGuestState)
                : block;
            _helperStateDirty = identity.Options.TrackHelperStateWrites
                ? HelperStateSynchronization.Analyze(_block) : [];
            _checkpointPc = _block.Key.Pc;
            _plan = new RegisterAllocator(_block, identity.Target).Build();
            _hasCallbacks = _block.Instructions.Any(node => node.IsBarrier);
            _callbackLimits = new uint[_block.Instructions.Length];
            uint limit = _block.Terminal.Cycles;
            for (int position = _block.Instructions.Length - 1; position >= 0; position--)
            {
                _callbackLimits[position] = limit;
                if (_block.Instructions[position].Op == IrOp.Checkpoint)
                    limit = checked((uint)_block.Instructions[position].High);
            }
        }

        private static X64.Width Width(IrType type) => type switch
        {
            IrType.I32 => X64.Width.Dword,
            IrType.I64 => X64.Width.Qword,
            _ => throw new ArgumentException(IrErrors.Type)
        };

        private X64.Register ReadGeneral(Location location, X64.Register scratch)
        {
            X64.Width width = Width(location.Type);
            switch (location.Kind)
            {
                case LocationKind.Register:
                    return (X64.Register)location.Register;
                case LocationKind.Constant:
                    _emitter.MoveImmediate(unchecked((long)location.Low), scratch, width);
                    return scratch;
                case LocationKind.Home:
                    _emitter.Load(Homes, location.HomeOffset, scratch, width);
                    return scratch;
                default:
                    throw new ArgumentException(IrErrors.Allocation);
            }
        }

        private void WriteGeneral(Location location, X64.Register source)
        {
            switch (location.Kind)
            {
                case LocationKind.Discard:
                    return;
                case LocationKind.Register:
                    X64.Register destination = (X64.Register)location.Register;
                    if (source != destination)
                        _emitter.Move(source, destination, Width(location.Type));
                    return;
                case LocationKind.Home:
                    _emitter.Store(source, Homes, location.HomeOffset, Width(location.Type));
                    return;
                default:
                    throw new ArgumentException(IrErrors.Allocation);
            }
        }

        private int ReadVector(Location location, int scratch)
        {
            switch (location.Kind)
            {
                case LocationKind.Register:
                    return location.Register;
                case LocationKind.Home:
                    LoadVector(location.Type, Homes, location.HomeOffset, scratch);
                    return scratch;
                case LocationKind.Constant:
                    _emitter.MoveImmediate(unchecked((long)location.Low), AddressScratch, X64.Width.Qword);
                    _emitter.Store(AddressScratch, Context, FrameOffsets.Result, X64.Width.Qword);
                    if (location.Type == IrType.V128)
                    {
                        _emitter.MoveImmediate(unchecked((long)location.High), AddressScratch, X64.Width.Qword);
                        _emitter.Store(AddressScratch, Context,
                            checked(FrameOffsets.Result + sizeof(ulong)), X64.Width.Qword);
                    }
                    LoadVector(location.Type, Context, FrameOffsets.Result, scratch);
                    return scratch;
                default:
                    throw new ArgumentException(IrErrors.Allocation);
            }
        }

        private void WriteVector(Location location, int source)
        {
            switch (location.Kind)
            {
                case LocationKind.Discard:
                    return;
                case LocationKind.Register:
                    if (source != location.Register)
                        _emitter.MoveVector128(source, location.Register);
                    return;
                case LocationKind.Home:
                    StoreVector(location.Type, source, Homes, location.HomeOffset);
                    return;
                default:
                    throw new ArgumentException(IrErrors.Allocation);
            }
        }

        private void LoadVector(IrType type, X64.Register @base, int offset, int destination)
        {
            switch (type)
            {
                case IrType.F32: _emitter.LoadSingle(@base, offset, destination); break;
                case IrType.F64: _emitter.LoadDouble(@base, offset, destination); break;
                case IrType.V128: _emitter.LoadVector128(@base, offset, destination); break;
                default: throw new ArgumentException(IrErrors.Type);
            }
        }

        private void StoreVector(IrType type, int source, X64.Register @base, int offset)
        {
            switch (type)
            {
                case IrType.F32: _emitter.StoreSingle(source, @base, offset); break;
                case IrType.F64: _emitter.StoreDouble(source, @base, offset); break;
                case IrType.V128: _emitter.StoreVector128(source, @base, offset); break;
                default: throw new ArgumentException(IrErrors.Type);
            }
        }

        private void EmitTransfers(ReadOnlySpan<RegisterTransfer> transfers)
        {
            foreach (RegisterTransfer transfer in transfers)
            {
                Location value = transfer.Location;
                if (transfer.Kind == TransferKind.Save)
                {
                    if (value.IsVector)
                        StoreVector(value.Type, value.Register, Homes, value.HomeOffset);
                    else
                        _emitter.Store((X64.Register)value.Register, Homes, value.HomeOffset, Width(value.Type));
                }
                else
                {
                    if (value.IsVector)
                        LoadVector(value.Type, Homes, value.HomeOffset, value.Register);
                    else
                        _emitter.Load(Homes, value.HomeOffset, (X64.Register)value.Register, Width(value.Type));
                }
            }
        }

        private void EmitCopy(Location source, Location destination)
        {
            if (Integer(source.Type))
                WriteGeneral(destination, ReadGeneral(source, X64.Register.Rax));
            else
                WriteVector(destination, ReadVector(source, VectorScratch));
        }
    }
}
