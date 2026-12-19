namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class X86BlockCompiler
    {
        private const X86.Register Context = X86.Register.Esi;
        private const X86.Register Homes = X86.Register.Edi;
        private const int VectorScratch = 0;
        private const int SecondVectorScratch = 1;
        private readonly CodeIdentity _identity;
        private readonly IrBlock _block;
        private readonly RegisterPlan _plan;
        private readonly X86.Emitter _emitter = new();
        private readonly List<Native.Relocation> _fixups = [];
        private readonly bool _hasCallbacks;
        private readonly bool[] _helperStateDirty;
        private readonly uint[] _callbackLimits;
        private int _instructionIndex;

        internal X86BlockCompiler(CodeIdentity identity)
        {
            ValidateExecutionTarget(identity.Target);
            if (identity.Target.Architecture != Native.Architecture.X86)
                throw new ArgumentException(Native.AbiErrors.Platform);
            _identity = identity;
            IrBlock block = identity.ReadCompilationBlock();
            _block = identity.Options.Optimize
                ? Optimize(block, identity.Options.ForwardGuestState)
                : block;
            _plan = new RegisterAllocator(_block, identity.Target).Build();
            _helperStateDirty = identity.Options.TrackHelperStateWrites
                ? HelperStateSynchronization.Analyze(_block) : [];
            _checkpointPc = _block.Key.Pc;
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

        private X86.Register ReadWord(Location location, bool high, X86.Register scratch)
        {
            if (location.Type is not (IrType.I32 or IrType.I64) || high && location.Type != IrType.I64)
                throw new ArgumentException(IrErrors.Type);
            switch (location.Kind)
            {
                case LocationKind.Register:
                    return (X86.Register)(high ? location.HighRegister : location.Register);
                case LocationKind.Constant:
                    _emitter.MoveImmediate(unchecked((uint)(high ? location.Low >> 32 : location.Low)), scratch);
                    return scratch;
                case LocationKind.Home:
                    _emitter.Load(Homes, checked(location.HomeOffset + (high ? sizeof(uint) : 0)), scratch);
                    return scratch;
                default: throw new ArgumentException(IrErrors.Allocation);
            }
        }
        private void ReadPair(Location location)
        {
            X86.Register low = ReadWord(location, high: false, X86.Register.Eax);
            if (low != X86.Register.Eax) _emitter.Move(low, X86.Register.Eax);
            X86.Register high = ReadWord(location, high: true, X86.Register.Edx);
            if (high != X86.Register.Edx) _emitter.Move(high, X86.Register.Edx);
        }
        private void WriteWord(Location location, X86.Register source)
        {
            if (location.Kind == LocationKind.Register)
            {
                if ((X86.Register)location.Register != source)
                    _emitter.Move(source, (X86.Register)location.Register);
            }
            else if (location.Kind == LocationKind.Home)
                _emitter.Store(source, Homes, location.HomeOffset);
            else if (location.Kind != LocationKind.Discard)
                throw new ArgumentException(IrErrors.Allocation);
        }
        private void WritePair(Location location)
        {
            if (location.Kind == LocationKind.Register)
            {
                _emitter.Move(X86.Register.Eax, (X86.Register)location.Register);
                _emitter.Move(X86.Register.Edx, (X86.Register)location.HighRegister);
            }
            else if (location.Kind == LocationKind.Home)
            {
                _emitter.Store(X86.Register.Eax, Homes, location.HomeOffset);
                _emitter.Store(X86.Register.Edx, Homes, checked(location.HomeOffset + sizeof(uint)));
            }
            else if (location.Kind != LocationKind.Discard)
                throw new ArgumentException(IrErrors.Allocation);
        }
        private void LoadVector(IrType type, X86.Register origin, int offset, int destination)
        {
            switch (type)
            {
                case IrType.F32: _emitter.LoadSingle(origin, offset, destination); break;
                case IrType.F64: _emitter.LoadDouble(origin, offset, destination); break;
                case IrType.V128: _emitter.LoadVector128(origin, offset, destination); break;
                default: throw new ArgumentException(IrErrors.Type);
            }
        }
        private void StoreVector(IrType type, int source, X86.Register origin, int offset)
        {
            switch (type)
            {
                case IrType.F32: _emitter.StoreSingle(source, origin, offset); break;
                case IrType.F64: _emitter.StoreDouble(source, origin, offset); break;
                case IrType.V128: _emitter.StoreVector128(source, origin, offset); break;
                default: throw new ArgumentException(IrErrors.Type);
            }
        }
        private void StoreConstantWord(X86.Register origin, int offset, uint value)
        {
            _emitter.MoveImmediate(value, X86.Register.Eax);
            _emitter.Store(X86.Register.Eax, origin, offset);
        }
        private int ReadVector(Location location, int scratch)
        {
            if (location.Kind == LocationKind.Register)
                return location.Register;
            if (location.Kind == LocationKind.Home)
                LoadVector(location.Type, Homes, location.HomeOffset, scratch);
            else if (location.Kind == LocationKind.Constant)
            {
                StoreConstantWord(Context, FrameOffsets.Result, unchecked((uint)location.Low));
                StoreConstantWord(Context, FrameOffsets.Result + sizeof(uint), unchecked((uint)(location.Low >> 32)));
                StoreConstantWord(Context, FrameOffsets.Result + sizeof(ulong), unchecked((uint)location.High));
                StoreConstantWord(Context, FrameOffsets.Result + sizeof(ulong) + sizeof(uint), unchecked((uint)(location.High >> 32)));
                LoadVector(location.Type, Context, FrameOffsets.Result, scratch);
            }
            else throw new ArgumentException(IrErrors.Allocation);
            return scratch;
        }
        private void WriteVector(Location location, int source)
        {
            if (location.Kind == LocationKind.Register)
            {
                if (location.Register != source)
                    _emitter.MoveVector128(source, location.Register);
            }
            else if (location.Kind == LocationKind.Home)
                StoreVector(location.Type, source, Homes, location.HomeOffset);
            else if (location.Kind != LocationKind.Discard)
                throw new ArgumentException(IrErrors.Allocation);
        }
        private void EmitTransfers(ReadOnlySpan<RegisterTransfer> transfers)
        {
            foreach (RegisterTransfer transfer in transfers)
            {
                Location value = transfer.Location;
                bool restore = transfer.Kind == TransferKind.Reload;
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
    }
}
