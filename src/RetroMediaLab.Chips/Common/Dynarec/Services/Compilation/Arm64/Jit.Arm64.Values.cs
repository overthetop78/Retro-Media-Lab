namespace RetroMediaLab.Chips.Common.Dynarec;
internal static partial class Jit
{
    internal sealed partial class Arm64BlockCompiler
    {
        private const Arm64.Register Context = Arm64.Register.X28;
        private const Arm64.Register Homes = Arm64.Register.X27;
        private const Arm64.Register AddressScratch = Arm64.Register.X16;
        private const Arm64.Register StateScratch = Arm64.Register.X17;
        private const int VectorScratch = 0;
        private const int SecondVectorScratch = 1;
        private readonly CodeIdentity _identity;
        private readonly IrBlock _block;
        private readonly RegisterPlan _plan;
        private readonly Arm64.Emitter _emitter = new();
        private readonly List<Native.Relocation> _fixups = [];
        private readonly bool _hasCallbacks;
        private readonly bool[] _helperStateDirty;
        private readonly uint[] _callbackLimits;
        private int _instructionIndex;

        internal Arm64BlockCompiler(CodeIdentity identity)
        {
            ValidateExecutionTarget(identity.Target);
            if (identity.Target.Architecture != Native.Architecture.Arm64)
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

        private static bool Wide(IrType type) => type switch
        {
            IrType.I32 => false,
            IrType.I64 => true,
            _ => throw new ArgumentException(IrErrors.Type)
        };
        private static int Bytes(IrType type) => type switch
        {
            IrType.I32 or IrType.F32 => sizeof(uint),
            IrType.I64 or IrType.F64 => sizeof(ulong),
            IrType.V128 => AllocationConstants.SlotBytes,
            _ => throw new ArgumentException(IrErrors.Type)
        };

        private Arm64.Register MemoryBase(Arm64.Register origin, int offset, int bytes, out int encodedOffset)
        {
            if ((offset >= 0 && offset % bytes == 0 &&
                 offset / bytes <= Arm64.JitEncoding.ScalarMemoryImmediate) ||
                offset is >= Arm64.JitEncoding.SignedMemoryMinimum and <= Arm64.JitEncoding.SignedMemoryMaximum)
            {
                encodedOffset = offset;
                return origin;
            }
            if (origin == AddressScratch)
                throw new ArgumentException(IrErrors.Allocation);
            _emitter.MoveImmediate(unchecked((ulong)(long)offset), AddressScratch);
            _emitter.Add(origin, AddressScratch, AddressScratch);
            encodedOffset = 0;
            return AddressScratch;
        }

        private void LoadGeneral(Arm64.Register origin, int offset, Arm64.Register destination, int bytes)
        {
            Arm64.Register pointer = MemoryBase(origin, offset, bytes, out int displacement);
            _emitter.Load(pointer, displacement, destination, bytes);
        }
        private void StoreGeneral(Arm64.Register source, Arm64.Register origin, int offset, int bytes)
        {
            if (source == AddressScratch)
                throw new ArgumentException(IrErrors.Allocation);
            Arm64.Register pointer = MemoryBase(origin, offset, bytes, out int displacement);
            _emitter.Store(source, pointer, displacement, bytes);
        }
        private void LoadVector(Arm64.Register origin, int offset, int destination, IrType type)
        {
            Arm64.Register pointer = MemoryBase(origin, offset, Bytes(type), out int displacement);
            switch (type)
            {
                case IrType.F32: _emitter.LoadSingle(pointer, displacement, destination); break;
                case IrType.F64: _emitter.LoadDouble(pointer, displacement, destination); break;
                case IrType.V128: _emitter.LoadVector128(pointer, displacement, destination); break;
                default: throw new ArgumentException(IrErrors.Type);
            }
        }
        private void StoreVector(int source, Arm64.Register origin, int offset, IrType type)
        {
            Arm64.Register pointer = MemoryBase(origin, offset, Bytes(type), out int displacement);
            switch (type)
            {
                case IrType.F32: _emitter.StoreSingle(source, pointer, displacement); break;
                case IrType.F64: _emitter.StoreDouble(source, pointer, displacement); break;
                case IrType.V128: _emitter.StoreVector128(source, pointer, displacement); break;
                default: throw new ArgumentException(IrErrors.Type);
            }
        }

        private Arm64.Register ReadGeneral(Location location, Arm64.Register scratch)
        {
            bool wide = Wide(location.Type);
            switch (location.Kind)
            {
                case LocationKind.Register: return (Arm64.Register)location.Register;
                case LocationKind.Constant:
                    _emitter.MoveImmediate(wide ? location.Low : unchecked((uint)location.Low), scratch, wide);
                    return scratch;
                case LocationKind.Home:
                    LoadGeneral(Homes, location.HomeOffset, scratch, Bytes(location.Type));
                    return scratch;
                default: throw new ArgumentException(IrErrors.Allocation);
            }
        }
        private void WriteGeneral(Location location, Arm64.Register source)
        {
            if (location.Kind == LocationKind.Register)
            {
                if ((Arm64.Register)location.Register != source)
                    _emitter.Move(source, (Arm64.Register)location.Register, Wide(location.Type));
            }
            else if (location.Kind == LocationKind.Home)
                StoreGeneral(source, Homes, location.HomeOffset, Bytes(location.Type));
            else if (location.Kind != LocationKind.Discard)
                throw new ArgumentException(IrErrors.Allocation);
        }
        private int ReadVector(Location location, int scratch)
        {
            if (location.Kind == LocationKind.Register)
                return location.Register;
            if (location.Kind == LocationKind.Home)
                LoadVector(Homes, location.HomeOffset, scratch, location.Type);
            else if (location.Kind == LocationKind.Constant)
            {
                _emitter.MoveImmediate(location.Low, Arm64.Register.X0);
                StoreGeneral(Arm64.Register.X0, Context, FrameOffsets.Result, sizeof(ulong));
                _emitter.MoveImmediate(location.High, Arm64.Register.X0);
                StoreGeneral(Arm64.Register.X0, Context, FrameOffsets.Result + sizeof(ulong), sizeof(ulong));
                LoadVector(Context, FrameOffsets.Result, scratch, location.Type);
            }
            else
                throw new ArgumentException(IrErrors.Allocation);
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
                StoreVector(source, Homes, location.HomeOffset, location.Type);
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
    }
}
