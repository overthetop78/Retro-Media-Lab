using Contracts = RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh2CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Sh2CompilationConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Common;

internal partial class Sh2<TBus> where TBus : Contracts.ISh2Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        private Dynarec.Value Both(Dynarec.Value first, Dynarec.Value second) => Binary(Dynarec.IrOp.And, first, second);
        private Dynarec.Value LoadWide(Sh2CompilationConstants.Word field)
            => _b.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I64, auxiliary: (int)field);
        private Dynarec.Value UnsignedAddress(Dynarec.Value address) => Wide(address, false);
        private Dynarec.Value ReadMetadata(ulong space, Dynarec.Value address, int bytes)
            => ReadMemory(UnsignedAddress(address), Dynarec.DataType.I32,
                RequiredViewAccess(space, bytes, false));
        private Dynarec.Value ReadPointer(ulong space, Dynarec.Value page)
            => ReadMemory(UnsignedAddress(Binary(Dynarec.IrOp.Multiply, page, U((uint)IntPtr.Size))), Dynarec.DataType.I64,
                RequiredViewAccess(space, IntPtr.Size, false));
        private Dynarec.Value ReadFastBytes(ulong space, Dynarec.Value address, int bytes)
            => ReadMemory(UnsignedAddress(address), Dynarec.DataType.I32,
                RequiredViewAccess(space, bytes, true));
        private bool HasProfile(ulong bit) => (_key.Variant & bit) != 0;
        private Dynarec.Value RuntimeMemoryFlag(Sh2CompilationConstants.MemoryFlags flag)
            => NonZero(And(Load(Sh2CompilationConstants.Word.RuntimeMemoryFlags), (uint)flag));
        private void PublishRead(Dynarec.Value value)
        {
            Store(Sh2CompilationConstants.Word.ReadValue, value);
            Store(Sh2CompilationConstants.Word.ReadSucceeded, U(1));
        }
        private Dynarec.Value ReadUncached(Dynarec.Value address, int bytes)
            => CallValue(bytes switch
            {
                sizeof(byte) => Sh2CompilationConstants.Helper.Read8,
                sizeof(ushort) => Sh2CompilationConstants.Helper.Read16,
                sizeof(uint) => Sh2CompilationConstants.Helper.Read32,
                _ => throw new ArgumentOutOfRangeException(nameof(bytes))
            }, address);
        // The bus stores host-order words. A miss must undo exactly the same
        // address or data permutation before an access reaches a device.
        private Dynarec.Value ReadWordRegion(Dynarec.Value address, int bytes)
        {
            var miss = bytes switch
            {
                sizeof(byte) => Sh2CompilationConstants.Helper.WordMiss8,
                sizeof(ushort) => Sh2CompilationConstants.Helper.WordMiss16,
                sizeof(uint) => Sh2CompilationConstants.Helper.WordMiss32,
                _ => throw new ArgumentOutOfRangeException(nameof(bytes))
            };
            Dynarec.Value beforeDeadline = EmitBinary(Dynarec.IrOp.LessUnsigned,
                LoadWide(Sh2CompilationConstants.Word.Cycles), LoadWide(Sh2CompilationConstants.Word.BusDeadline), Dynarec.DataType.I32);
            int mapped = _b.CreateBlock(), bus = _b.CreateBlock(), done = _b.CreateBlock();
            _b.Branch(beforeDeadline, mapped, bus);
            _b.SelectBlock(mapped);
            Dynarec.Value offset = bytes == sizeof(byte) && BitConverter.IsLittleEndian ? Xor(address, U(1)) : address;
            var access = RequiredViewAccess(Sh2CompilationConstants.Space.Words, bytes, false) with { ReadService = (int)miss };
            Dynarec.Value word = ReadMemory(UnsignedAddress(offset), Dynarec.DataType.I32, access);
            if (bytes == sizeof(uint) && BitConverter.IsLittleEndian)
                word = Or(Shl(word, Sh2CompilationConstants.OpcodeBits), Shr(word, Sh2CompilationConstants.OpcodeBits));
            Store(Sh2CompilationConstants.Word.ReadValue, word);
            _b.Jump(done);
            _b.SelectBlock(bus);
            Store(Sh2CompilationConstants.Word.ReadValue, ReadUncached(address, bytes));
            _b.Jump(done);
            _b.SelectBlock(done);
            return Load(Sh2CompilationConstants.Word.ReadValue);
        }

        private Dynarec.Value ReadNativeBus(Dynarec.Value address, int bytes)
        {
            if (HasProfile(Sh2CompilationConstants.WordReadProfile)) return ReadWordRegion(address, bytes);
            if (!HasProfile(Sh2CompilationConstants.MappedReadProfile | Sh2CompilationConstants.CachedReadProfile)) return ReadUncached(address, bytes);
            Store(Sh2CompilationConstants.Word.ReadSucceeded, U(0));
            Dynarec.Value beforeDeadline = EmitBinary(Dynarec.IrOp.LessUnsigned,
                LoadWide(Sh2CompilationConstants.Word.Cycles), LoadWide(Sh2CompilationConstants.Word.BusDeadline), Dynarec.DataType.I32);
            BeginIf(beforeDeadline);
            if (HasProfile(Sh2CompilationConstants.MappedReadProfile)) EmitMappedRead(address, bytes);
            if (HasProfile(Sh2CompilationConstants.CachedReadProfile))
            {
                BeginIf(Equal(Load(Sh2CompilationConstants.Word.ReadSucceeded), 0));
                EmitCachedRead(address, bytes);
                EndIf();
            }
            EndIf();
            BeginIf(Equal(Load(Sh2CompilationConstants.Word.ReadSucceeded), 0));
            Store(Sh2CompilationConstants.Word.ReadValue, ReadUncached(address, bytes));
            EndIf();
            return Load(Sh2CompilationConstants.Word.ReadValue);
        }
        private void EmitMappedRead(Dynarec.Value address, int bytes)
        {
            BeginIf(Both(RuntimeMemoryFlag(Sh2CompilationConstants.MemoryFlags.Mapped),
                Binary(Dynarec.IrOp.LessUnsigned, address, U(Sh2CompilationConstants.MappedEnd))));
            Store(Sh2CompilationConstants.Word.ReadAllowed, U(1));
            BeginIf(Both(RuntimeMemoryFlag(Sh2CompilationConstants.MemoryFlags.MapControl),
                Binary(Dynarec.IrOp.LessUnsigned, address, U(Sh2CompilationConstants.UncachedStart))));
            Dynarec.Value policy = NonZero(ReadMetadata(Sh2CompilationConstants.Space.MapPolicy, U(0), sizeof(byte)));
            Dynarec.Value enabled = NonZero(And(ReadMetadata(Sh2CompilationConstants.Space.MapControl, U(Sh2CompilationConstants.CacheControlOffset), sizeof(byte)), Sh2CompilationConstants.CacheEnabled));
            Store(Sh2CompilationConstants.Word.ReadAllowed, Equal(Both(policy, enabled), 0));
            EndIf();
            BeginIf(Load(Sh2CompilationConstants.Word.ReadAllowed));
            Dynarec.Value physical = And(address, Sh2CompilationConstants.PhysicalMask);
            Dynarec.Value page = Shr(physical, Sh2CompilationConstants.ReadPageShift);
            Dynarec.Value offset = And(physical, Sh2CompilationConstants.ReadPageBytes - 1);
            Dynarec.Value pointer = ReadPointer(Sh2CompilationConstants.Space.Pointers, page);
            Dynarec.Value present = EmitBinary(Dynarec.IrOp.LessUnsigned, Constant(0UL), pointer, Dynarec.DataType.I32);
            Dynarec.Value within = Equal(Binary(Dynarec.IrOp.LessUnsigned, U((uint)(Sh2CompilationConstants.ReadPageBytes - bytes)), offset), 0);
            BeginIf(Both(present, within));
            Dynarec.Value shadow = ReadPointer(Sh2CompilationConstants.Space.ShadowPointers, page);
            Dynarec.Value same = EmitBinary(Dynarec.IrOp.Equal, pointer, shadow, Dynarec.DataType.I32);
            BeginIf(Equal(same, 0));
            Call(Sh2CompilationConstants.Helper.RefreshReadPage, page);
            EndIf();
            BeginIf(same);
            PublishRead(ReadFastBytes(Sh2CompilationConstants.Space.Physical, physical, bytes));
            EndIf();
            EndIf();
            EndIf();
            EndIf();
        }
        private void EmitCachedRead(Dynarec.Value address, int bytes)
        {
            BeginIf(RuntimeMemoryFlag(Sh2CompilationConstants.MemoryFlags.Cached));
            BeginIf(NonZero(ReadMetadata(Sh2CompilationConstants.Space.CachePolicy, U(0), sizeof(byte))));
            Dynarec.Value cacheRam = Equal(Shr(address, Sh2CompilationConstants.CacheRamAreaShift), Sh2CompilationConstants.CacheRamArea);
            BeginIf(cacheRam);
            PublishRead(ReadFastBytes(Sh2CompilationConstants.Space.Cache, And(address, (uint)(Sh2CompilationConstants.CacheBytes - bytes)), bytes));
            EndIf();
            BeginIf(Equal(cacheRam, 0));
            Dynarec.Value lowRom = Binary(Dynarec.IrOp.LessUnsigned, address, U(Sh2CompilationConstants.PureRomEnd));
            Dynarec.Value cartridgeOrRam = Both(
                Equal(Binary(Dynarec.IrOp.LessUnsigned, address, U(Sh2CompilationConstants.PureCartridgeStart)), 0),
                Binary(Dynarec.IrOp.LessUnsigned, address, U(Sh2CompilationConstants.PureRamEnd)));
            Dynarec.Value eligible = Both(Binary(Dynarec.IrOp.LessUnsigned, address, U(Sh2CompilationConstants.UncachedStart)), Or(lowRom, cartridgeOrRam));
            BeginIf(eligible);
            Dynarec.Value control = ReadMetadata(Sh2CompilationConstants.Space.Control, U(Sh2CompilationConstants.CacheControlOffset), sizeof(byte));
            Dynarec.Value enabled = Equal(And(control, Sh2CompilationConstants.CacheReadModeMask), Sh2CompilationConstants.CacheEnabled);
            Dynarec.Value offset = And(address, Sh2CompilationConstants.CacheLineBytes - 1);
            Dynarec.Value within = Equal(Binary(Dynarec.IrOp.LessUnsigned, U((uint)(Sh2CompilationConstants.CacheLineBytes - bytes)), offset), 0);
            BeginIf(Both(enabled, within));
            Dynarec.Value set = And(Shr(address, Sh2CompilationConstants.CacheLineShift), Sh2CompilationConstants.CacheSets - 1);
            Dynarec.Value tag = Shr(address, Sh2CompilationConstants.CacheTagShift);
            for (int way = Sh2CompilationConstants.CacheWays - 1; way >= 0; way--)
            {
                Dynarec.Value allowed = way < Sh2CompilationConstants.CacheWays / 2 ? Equal(And(control, Sh2CompilationConstants.CacheTwoWays), 0) : U(1);
                BeginIf(Both(Equal(Load(Sh2CompilationConstants.Word.ReadSucceeded), 0), allowed));
                Dynarec.Value index = Add(set, U((uint)(way * Sh2CompilationConstants.CacheSets)));
                BeginIf(NonZero(ReadMetadata(Sh2CompilationConstants.Space.Valid, index, sizeof(byte))));
                Dynarec.Value cachedTag = ReadMetadata(Sh2CompilationConstants.Space.Tags, Binary(Dynarec.IrOp.Multiply, index, U(sizeof(uint))), sizeof(uint));
                BeginIf(Binary(Dynarec.IrOp.Equal, cachedTag, tag));
                Dynarec.Value lru = ReadMetadata(Sh2CompilationConstants.Space.Lru, set, sizeof(byte));
                Dynarec.Value nextLru = way switch
                {
                    0 => And(lru, Sh2CompilationConstants.LruWay0Mask),
                    1 => Or(And(lru, Sh2CompilationConstants.LruWay1Mask), U(Sh2CompilationConstants.LruWay1Bits)),
                    2 => Or(And(lru, Sh2CompilationConstants.LruWay2Mask), U(Sh2CompilationConstants.LruWay2Bits)),
                    _ => Or(lru, U(Sh2CompilationConstants.LruWay3Bits))
                };
                WriteMemory(UnsignedAddress(set), nextLru,
                    RequiredViewAccess(Sh2CompilationConstants.Space.Lru, sizeof(byte), false));
                Dynarec.Value cacheOffset = Add(Binary(Dynarec.IrOp.Multiply, index, U(Sh2CompilationConstants.CacheLineBytes)), offset);
                PublishRead(ReadFastBytes(Sh2CompilationConstants.Space.Cache, cacheOffset, bytes));
                EndIf();
                EndIf();
                EndIf();
            }
            EndIf();
            EndIf();
            EndIf();
            EndIf();
            EndIf();
        }
    }
}
