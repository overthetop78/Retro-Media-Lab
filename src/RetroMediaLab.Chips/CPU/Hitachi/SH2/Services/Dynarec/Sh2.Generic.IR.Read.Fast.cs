using DynarecApi = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Sh2GenericJitConstants = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2GenericJitConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

public partial class Sh2<TBus> where TBus : Contracts.ISh2Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        private DynarecApi.Value Both(DynarecApi.Value first, DynarecApi.Value second) => Binary(DynarecApi.IrOp.And, first, second);
        private DynarecApi.Value LoadWide(Sh2GenericJitConstants.Word field) => _b.LoadState(_layout[field], DynarecApi.IrType.I64);
        private DynarecApi.Value UnsignedAddress(DynarecApi.Value address) => Wide(address, false);
        private DynarecApi.Value ReadMetadata(ulong space, DynarecApi.Value address, int bytes)
            => _b.Read(UnsignedAddress(address), DynarecApi.IrType.I32,
                new DynarecApi.Access(space, bytes, 1, DynarecApi.ByteOrder.Little, false));
        private DynarecApi.Value ReadPointer(ulong space, DynarecApi.Value page)
            => _b.Read(UnsignedAddress(Binary(DynarecApi.IrOp.Multiply, page, U((uint)IntPtr.Size))), DynarecApi.IrType.I64,
                new DynarecApi.Access(space, IntPtr.Size, 1, DynarecApi.ByteOrder.Little, false));
        private DynarecApi.Value ReadFastBytes(ulong space, DynarecApi.Value address, int bytes)
            => _b.Read(UnsignedAddress(address), DynarecApi.IrType.I32,
                new DynarecApi.Access(space, bytes, 1, DynarecApi.ByteOrder.Big, false));
        private bool HasProfile(ulong bit) => (_key.Variant & bit) != 0;
        private DynarecApi.Value RuntimeMemoryFlag(Sh2GenericJitConstants.MemoryFlags flag)
            => NonZero(And(Load(Sh2GenericJitConstants.Word.RuntimeMemoryFlags), (uint)flag));
        private void PublishRead(DynarecApi.Value value)
        {
            Store(Sh2GenericJitConstants.Word.ReadValue, value);
            Store(Sh2GenericJitConstants.Word.ReadSucceeded, U(1));
        }
        private DynarecApi.Value ReadUncached(DynarecApi.Value address, int bytes)
            => CallValue(bytes switch
            {
                sizeof(byte) => Sh2GenericJitConstants.Helper.Read8,
                sizeof(ushort) => Sh2GenericJitConstants.Helper.Read16,
                sizeof(uint) => Sh2GenericJitConstants.Helper.Read32,
                _ => throw new ArgumentOutOfRangeException(nameof(bytes))
            }, address);
        private DynarecApi.Value ReadNativeBus(DynarecApi.Value address, int bytes)
        {
            if (!HasProfile(Sh2GenericJitConstants.MappedReadProfile | Sh2GenericJitConstants.CachedReadProfile)) return ReadUncached(address, bytes);
            Store(Sh2GenericJitConstants.Word.ReadSucceeded, U(0));
            DynarecApi.Value beforeDeadline = _b.Binary(DynarecApi.IrOp.LessUnsigned,
                LoadWide(Sh2GenericJitConstants.Word.Cycles), LoadWide(Sh2GenericJitConstants.Word.BusDeadline), DynarecApi.IrType.I32);
            _b.BeginIf(beforeDeadline);
            if (HasProfile(Sh2GenericJitConstants.MappedReadProfile)) EmitMappedRead(address, bytes);
            if (HasProfile(Sh2GenericJitConstants.CachedReadProfile))
            {
                _b.BeginIf(Equal(Load(Sh2GenericJitConstants.Word.ReadSucceeded), 0));
                EmitCachedRead(address, bytes);
                _b.EndIf();
            }
            _b.EndIf();
            _b.BeginIf(Equal(Load(Sh2GenericJitConstants.Word.ReadSucceeded), 0));
            Store(Sh2GenericJitConstants.Word.ReadValue, ReadUncached(address, bytes));
            _b.EndIf();
            return Load(Sh2GenericJitConstants.Word.ReadValue);
        }
        private void EmitMappedRead(DynarecApi.Value address, int bytes)
        {
            _b.BeginIf(Both(RuntimeMemoryFlag(Sh2GenericJitConstants.MemoryFlags.Mapped),
                Binary(DynarecApi.IrOp.LessUnsigned, address, U(Sh2GenericJitConstants.MappedEnd))));
            Store(Sh2GenericJitConstants.Word.ReadAllowed, U(1));
            _b.BeginIf(Both(RuntimeMemoryFlag(Sh2GenericJitConstants.MemoryFlags.MapControl),
                Binary(DynarecApi.IrOp.LessUnsigned, address, U(Sh2GenericJitConstants.UncachedStart))));
            DynarecApi.Value policy = NonZero(ReadMetadata(Sh2GenericJitConstants.Space.MapPolicy, U(0), sizeof(byte)));
            DynarecApi.Value enabled = NonZero(And(ReadMetadata(Sh2GenericJitConstants.Space.MapControl, U(Sh2GenericJitConstants.CacheControlOffset), sizeof(byte)), Sh2GenericJitConstants.CacheEnabled));
            Store(Sh2GenericJitConstants.Word.ReadAllowed, Equal(Both(policy, enabled), 0));
            _b.EndIf();
            _b.BeginIf(Load(Sh2GenericJitConstants.Word.ReadAllowed));
            DynarecApi.Value physical = And(address, Sh2GenericJitConstants.PhysicalMask);
            DynarecApi.Value page = Shr(physical, Sh2GenericJitConstants.ReadPageShift);
            DynarecApi.Value offset = And(physical, Sh2GenericJitConstants.ReadPageBytes - 1);
            DynarecApi.Value pointer = ReadPointer(Sh2GenericJitConstants.Space.Pointers, page);
            DynarecApi.Value present = _b.Binary(DynarecApi.IrOp.LessUnsigned, _b.Constant(0UL), pointer, DynarecApi.IrType.I32);
            DynarecApi.Value within = Equal(Binary(DynarecApi.IrOp.LessUnsigned, U((uint)(Sh2GenericJitConstants.ReadPageBytes - bytes)), offset), 0);
            _b.BeginIf(Both(present, within));
            DynarecApi.Value shadow = ReadPointer(Sh2GenericJitConstants.Space.ShadowPointers, page);
            DynarecApi.Value same = _b.Binary(DynarecApi.IrOp.Equal, pointer, shadow, DynarecApi.IrType.I32);
            _b.BeginIf(Equal(same, 0));
            Call(Sh2GenericJitConstants.Helper.RefreshReadPage, page);
            _b.EndIf();
            PublishRead(ReadFastBytes(Sh2GenericJitConstants.Space.Physical, physical, bytes));
            _b.EndIf();
            _b.EndIf();
            _b.EndIf();
        }
        private void EmitCachedRead(DynarecApi.Value address, int bytes)
        {
            _b.BeginIf(RuntimeMemoryFlag(Sh2GenericJitConstants.MemoryFlags.Cached));
            _b.BeginIf(NonZero(ReadMetadata(Sh2GenericJitConstants.Space.CachePolicy, U(0), sizeof(byte))));
            DynarecApi.Value cacheRam = Equal(Shr(address, Sh2GenericJitConstants.CacheRamAreaShift), Sh2GenericJitConstants.CacheRamArea);
            _b.BeginIf(cacheRam);
            PublishRead(ReadFastBytes(Sh2GenericJitConstants.Space.Cache, And(address, (uint)(Sh2GenericJitConstants.CacheBytes - bytes)), bytes));
            _b.EndIf();
            _b.BeginIf(Equal(cacheRam, 0));
            DynarecApi.Value lowRom = Binary(DynarecApi.IrOp.LessUnsigned, address, U(Sh2GenericJitConstants.PureRomEnd));
            DynarecApi.Value cartridgeOrRam = Both(
                Equal(Binary(DynarecApi.IrOp.LessUnsigned, address, U(Sh2GenericJitConstants.PureCartridgeStart)), 0),
                Binary(DynarecApi.IrOp.LessUnsigned, address, U(Sh2GenericJitConstants.PureRamEnd)));
            DynarecApi.Value eligible = Both(Binary(DynarecApi.IrOp.LessUnsigned, address, U(Sh2GenericJitConstants.UncachedStart)), Or(lowRom, cartridgeOrRam));
            _b.BeginIf(eligible);
            DynarecApi.Value control = ReadMetadata(Sh2GenericJitConstants.Space.Control, U(Sh2GenericJitConstants.CacheControlOffset), sizeof(byte));
            DynarecApi.Value enabled = Equal(And(control, Sh2GenericJitConstants.CacheReadModeMask), Sh2GenericJitConstants.CacheEnabled);
            DynarecApi.Value offset = And(address, Sh2GenericJitConstants.CacheLineBytes - 1);
            DynarecApi.Value within = Equal(Binary(DynarecApi.IrOp.LessUnsigned, U((uint)(Sh2GenericJitConstants.CacheLineBytes - bytes)), offset), 0);
            _b.BeginIf(Both(enabled, within));
            DynarecApi.Value set = And(Shr(address, Sh2GenericJitConstants.CacheLineShift), Sh2GenericJitConstants.CacheSets - 1);
            DynarecApi.Value tag = Shr(address, Sh2GenericJitConstants.CacheTagShift);
            for (int way = Sh2GenericJitConstants.CacheWays - 1; way >= 0; way--)
            {
                DynarecApi.Value allowed = way < Sh2GenericJitConstants.CacheWays / 2 ? Equal(And(control, Sh2GenericJitConstants.CacheTwoWays), 0) : U(1);
                _b.BeginIf(Both(Equal(Load(Sh2GenericJitConstants.Word.ReadSucceeded), 0), allowed));
                DynarecApi.Value index = Add(set, U((uint)(way * Sh2GenericJitConstants.CacheSets)));
                _b.BeginIf(NonZero(ReadMetadata(Sh2GenericJitConstants.Space.Valid, index, sizeof(byte))));
                DynarecApi.Value cachedTag = ReadMetadata(Sh2GenericJitConstants.Space.Tags, Binary(DynarecApi.IrOp.Multiply, index, U(sizeof(uint))), sizeof(uint));
                _b.BeginIf(Binary(DynarecApi.IrOp.Equal, cachedTag, tag));
                DynarecApi.Value lru = ReadMetadata(Sh2GenericJitConstants.Space.Lru, set, sizeof(byte));
                DynarecApi.Value nextLru = way switch
                {
                    0 => And(lru, Sh2GenericJitConstants.LruWay0Mask),
                    1 => Or(And(lru, Sh2GenericJitConstants.LruWay1Mask), U(Sh2GenericJitConstants.LruWay1Bits)),
                    2 => Or(And(lru, Sh2GenericJitConstants.LruWay2Mask), U(Sh2GenericJitConstants.LruWay2Bits)),
                    _ => Or(lru, U(Sh2GenericJitConstants.LruWay3Bits))
                };
                _b.Write(UnsignedAddress(set), nextLru,
                    new DynarecApi.Access(Sh2GenericJitConstants.Space.Lru, sizeof(byte), 1, DynarecApi.ByteOrder.Little, false));
                DynarecApi.Value cacheOffset = Add(Binary(DynarecApi.IrOp.Multiply, index, U(Sh2GenericJitConstants.CacheLineBytes)), offset);
                PublishRead(ReadFastBytes(Sh2GenericJitConstants.Space.Cache, cacheOffset, bytes));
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
