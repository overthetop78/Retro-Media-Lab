using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2GenericJitConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

public partial class Sh2<TBus> where TBus : Contracts.ISh2Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        private J.Value Both(J.Value first, J.Value second) => Binary(J.IrOp.And, first, second);
        private J.Value LoadWide(N.Word field) => _b.LoadState(_layout[field], J.IrType.I64);
        private J.Value UnsignedAddress(J.Value address) => Wide(address, false);
        private J.Value ReadMetadata(ulong space, J.Value address, int bytes)
            => _b.Read(UnsignedAddress(address), J.IrType.I32,
                new J.Access(space, bytes, 1, J.ByteOrder.Little, false));
        private J.Value ReadPointer(ulong space, J.Value page)
            => _b.Read(UnsignedAddress(Binary(J.IrOp.Multiply, page, U((uint)IntPtr.Size))), J.IrType.I64,
                new J.Access(space, IntPtr.Size, 1, J.ByteOrder.Little, false));
        private J.Value ReadFastBytes(ulong space, J.Value address, int bytes)
            => _b.Read(UnsignedAddress(address), J.IrType.I32,
                new J.Access(space, bytes, 1, J.ByteOrder.Big, false));
        private bool HasProfile(ulong bit) => (_key.Variant & bit) != 0;
        private J.Value RuntimeMemoryFlag(N.MemoryFlags flag)
            => NonZero(And(Load(N.Word.RuntimeMemoryFlags), (uint)flag));
        private void PublishRead(J.Value value)
        {
            Store(N.Word.ReadValue, value);
            Store(N.Word.ReadSucceeded, U(1));
        }
        private J.Value ReadUncached(J.Value address, int bytes)
            => CallValue(bytes switch
            {
                sizeof(byte) => N.Helper.Read8,
                sizeof(ushort) => N.Helper.Read16,
                sizeof(uint) => N.Helper.Read32,
                _ => throw new ArgumentOutOfRangeException(nameof(bytes))
            }, address);
        private J.Value ReadNativeBus(J.Value address, int bytes)
        {
            if (!HasProfile(N.MappedReadProfile | N.CachedReadProfile)) return ReadUncached(address, bytes);
            Store(N.Word.ReadSucceeded, U(0));
            J.Value beforeDeadline = _b.Binary(J.IrOp.LessUnsigned,
                LoadWide(N.Word.Cycles), LoadWide(N.Word.BusDeadline), J.IrType.I32);
            _b.BeginIf(beforeDeadline);
            if (HasProfile(N.MappedReadProfile)) EmitMappedRead(address, bytes);
            if (HasProfile(N.CachedReadProfile))
            {
                _b.BeginIf(Equal(Load(N.Word.ReadSucceeded), 0));
                EmitCachedRead(address, bytes);
                _b.EndIf();
            }
            _b.EndIf();
            _b.BeginIf(Equal(Load(N.Word.ReadSucceeded), 0));
            Store(N.Word.ReadValue, ReadUncached(address, bytes));
            _b.EndIf();
            return Load(N.Word.ReadValue);
        }
        private void EmitMappedRead(J.Value address, int bytes)
        {
            _b.BeginIf(Both(RuntimeMemoryFlag(N.MemoryFlags.Mapped),
                Binary(J.IrOp.LessUnsigned, address, U(N.MappedEnd))));
            Store(N.Word.ReadAllowed, U(1));
            _b.BeginIf(Both(RuntimeMemoryFlag(N.MemoryFlags.MapControl),
                Binary(J.IrOp.LessUnsigned, address, U(N.UncachedStart))));
            J.Value policy = NonZero(ReadMetadata(N.Space.MapPolicy, U(0), sizeof(byte)));
            J.Value enabled = NonZero(And(ReadMetadata(N.Space.MapControl, U(N.CacheControlOffset), sizeof(byte)), N.CacheEnabled));
            Store(N.Word.ReadAllowed, Equal(Both(policy, enabled), 0));
            _b.EndIf();
            _b.BeginIf(Load(N.Word.ReadAllowed));
            J.Value physical = And(address, N.PhysicalMask);
            J.Value page = Shr(physical, N.ReadPageShift);
            J.Value offset = And(physical, N.ReadPageBytes - 1);
            J.Value pointer = ReadPointer(N.Space.Pointers, page);
            J.Value present = _b.Binary(J.IrOp.LessUnsigned, _b.Constant(0UL), pointer, J.IrType.I32);
            J.Value within = Equal(Binary(J.IrOp.LessUnsigned, U((uint)(N.ReadPageBytes - bytes)), offset), 0);
            _b.BeginIf(Both(present, within));
            J.Value shadow = ReadPointer(N.Space.ShadowPointers, page);
            J.Value same = _b.Binary(J.IrOp.Equal, pointer, shadow, J.IrType.I32);
            _b.BeginIf(Equal(same, 0));
            Call(N.Helper.RefreshReadPage, page);
            _b.EndIf();
            PublishRead(ReadFastBytes(N.Space.Physical, physical, bytes));
            _b.EndIf();
            _b.EndIf();
            _b.EndIf();
        }
        private void EmitCachedRead(J.Value address, int bytes)
        {
            _b.BeginIf(RuntimeMemoryFlag(N.MemoryFlags.Cached));
            _b.BeginIf(NonZero(ReadMetadata(N.Space.CachePolicy, U(0), sizeof(byte))));
            J.Value cacheRam = Equal(Shr(address, N.CacheRamAreaShift), N.CacheRamArea);
            _b.BeginIf(cacheRam);
            PublishRead(ReadFastBytes(N.Space.Cache, And(address, (uint)(N.CacheBytes - bytes)), bytes));
            _b.EndIf();
            _b.BeginIf(Equal(cacheRam, 0));
            J.Value lowRom = Binary(J.IrOp.LessUnsigned, address, U(N.PureRomEnd));
            J.Value cartridgeOrRam = Both(
                Equal(Binary(J.IrOp.LessUnsigned, address, U(N.PureCartridgeStart)), 0),
                Binary(J.IrOp.LessUnsigned, address, U(N.PureRamEnd)));
            J.Value eligible = Both(Binary(J.IrOp.LessUnsigned, address, U(N.UncachedStart)), Or(lowRom, cartridgeOrRam));
            _b.BeginIf(eligible);
            J.Value control = ReadMetadata(N.Space.Control, U(N.CacheControlOffset), sizeof(byte));
            J.Value enabled = Equal(And(control, N.CacheReadModeMask), N.CacheEnabled);
            J.Value offset = And(address, N.CacheLineBytes - 1);
            J.Value within = Equal(Binary(J.IrOp.LessUnsigned, U((uint)(N.CacheLineBytes - bytes)), offset), 0);
            _b.BeginIf(Both(enabled, within));
            J.Value set = And(Shr(address, N.CacheLineShift), N.CacheSets - 1);
            J.Value tag = Shr(address, N.CacheTagShift);
            for (int way = N.CacheWays - 1; way >= 0; way--)
            {
                J.Value allowed = way < N.CacheWays / 2 ? Equal(And(control, N.CacheTwoWays), 0) : U(1);
                _b.BeginIf(Both(Equal(Load(N.Word.ReadSucceeded), 0), allowed));
                J.Value index = Add(set, U((uint)(way * N.CacheSets)));
                _b.BeginIf(NonZero(ReadMetadata(N.Space.Valid, index, sizeof(byte))));
                J.Value cachedTag = ReadMetadata(N.Space.Tags, Binary(J.IrOp.Multiply, index, U(sizeof(uint))), sizeof(uint));
                _b.BeginIf(Binary(J.IrOp.Equal, cachedTag, tag));
                J.Value lru = ReadMetadata(N.Space.Lru, set, sizeof(byte));
                J.Value nextLru = way switch
                {
                    0 => And(lru, N.LruWay0Mask),
                    1 => Or(And(lru, N.LruWay1Mask), U(N.LruWay1Bits)),
                    2 => Or(And(lru, N.LruWay2Mask), U(N.LruWay2Bits)),
                    _ => Or(lru, U(N.LruWay3Bits))
                };
                _b.Write(UnsignedAddress(set), nextLru,
                    new J.Access(N.Space.Lru, sizeof(byte), 1, J.ByteOrder.Little, false));
                J.Value cacheOffset = Add(Binary(J.IrOp.Multiply, index, U(N.CacheLineBytes)), offset);
                PublishRead(ReadFastBytes(N.Space.Cache, cacheOffset, bytes));
                _b.EndIf();
                _b.EndIf();
                _b.EndIf();
            }
            _b.EndIf();
            _b.EndIf();
            _b.EndIf();
            _b.EndIf();
            _b.EndIf();
        }
    }
}
