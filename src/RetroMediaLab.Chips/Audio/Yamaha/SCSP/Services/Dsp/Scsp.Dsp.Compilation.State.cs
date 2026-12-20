using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct PortableContext
        {
            public int Inputs, Shifted, YReg;
            public uint FrcReg, AdrsReg, MrdValue;
            public int NeedRead, NeedWrite;
            public uint IoAddr, WriteData, MdecCt;
            public int Rbl, Rbp;
            public uint RingMask, RingBase, RamWords;
        }

        private sealed partial class PortableEmitter
        {
            private readonly Dynarec.RegionBuilder _builder;
            private readonly int _entry;
            private readonly ulong _generation;
            private readonly Stack<int> _joins = new();
            private int _step;
            private static readonly Dynarec.StateField[] Fields = CreateFields();

            internal PortableEmitter(ulong generation)
            {
                _generation = generation;
                _builder = new(PortableFrontend.FrontendIdentity, new(0, 0, 0, 0),
                    Marshal.SizeOf<PortableContext>(), Fields);
                _entry = _builder.CreateBlock();
                _builder.SelectBlock(_entry);
            }
            private static Dynarec.StateField[] CreateFields()
            {
                var fields = new Dynarec.StateField[Marshal.SizeOf<PortableContext>() / sizeof(uint)];
                for (int i = 0; i < fields.Length; i++)
                    fields[i] = new(i, i * sizeof(uint), Dynarec.DataType.I32);
                return fields;
            }
            private static int Offset(string name) => Marshal.OffsetOf<PortableContext>(name).ToInt32();
            private Dynarec.Value U(uint value) => _builder.Constant(Dynarec.DataType.I32, value);
            private Dynarec.Value Wide(ulong value) => _builder.Constant(Dynarec.DataType.I64, value);
            private Dynarec.Value State(string name)
                => _builder.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I32, auxiliary: Offset(name) / sizeof(uint));
            private void State(string name, Dynarec.Value value)
                => _builder.Effect(Dynarec.IrOp.StoreState, value, Dynarec.Value.None,
                    Dynarec.Value.None, auxiliary: Offset(name) / sizeof(uint));
            private Dynarec.Value Binary(Dynarec.IrOp operation, Dynarec.Value left, Dynarec.Value right, Dynarec.DataType type)
                => _builder.Emit(operation, type, left, right);
            private Dynarec.Value Unary(Dynarec.IrOp operation, Dynarec.Value value, Dynarec.DataType type)
                => _builder.Emit(operation, type, value);
            private Dynarec.Value Choose(Dynarec.Value condition, Dynarec.Value taken, Dynarec.Value other)
                => _builder.Emit(Dynarec.IrOp.Select, taken.Type, condition, taken, other);
            private Dynarec.Value B(Dynarec.IrOp operation, Dynarec.Value left, Dynarec.Value right)
                => Binary(operation, left, right, Dynarec.DataType.I32);
            private Dynarec.Value Add(Dynarec.Value left, Dynarec.Value right) => B(Dynarec.IrOp.Add, left, right);
            private Dynarec.Value And(Dynarec.Value value, uint mask) => B(Dynarec.IrOp.And, value, U(mask));
            private Dynarec.Value Or(Dynarec.Value left, Dynarec.Value right) => B(Dynarec.IrOp.Or, left, right);
            private Dynarec.Value Xor(Dynarec.Value left, Dynarec.Value right) => B(Dynarec.IrOp.Xor, left, right);
            private Dynarec.Value Shl(Dynarec.Value value, uint bits) => B(Dynarec.IrOp.ShiftLeft, value, U(bits));
            private Dynarec.Value Shr(Dynarec.Value value, uint bits) => B(Dynarec.IrOp.ShiftRight, value, U(bits));
            private Dynarec.Value Sar(Dynarec.Value value, uint bits) => B(Dynarec.IrOp.ShiftArithmetic, value, U(bits));
            private Dynarec.Value Eq(Dynarec.Value left, Dynarec.Value right) => B(Dynarec.IrOp.Equal, left, right);
            private Dynarec.Value NotZero(Dynarec.Value value) => Eq(Eq(value, U(0)), U(0));
            private Dynarec.Value Sign(Dynarec.Value value, uint bits) => Sar(Shl(value, 32 - bits), 32 - bits);
            private Dynarec.Value Word(Dynarec.Value value) => And(value, ushort.MaxValue);
            private int Snapshot(bool committed)
                => _builder.AddExit(new((ulong)_step, 0, 0, 0), [], committed);

            private void BeginIf(Dynarec.Value condition)
            {
                int taken = _builder.CreateBlock(), join = _builder.CreateBlock();
                _builder.Branch(condition, taken, join);
                _joins.Push(join);
                _builder.SelectBlock(taken);
            }
            private void EndIf()
            {
                int join = _joins.Pop();
                _builder.Jump(join);
                _builder.SelectBlock(join);
            }
            private Dynarec.MemoryAccess Access(PortableSpace space, bool word, bool signed)
                => new((ulong)space, word ? sizeof(ushort) : sizeof(uint),
                    word ? sizeof(ushort) : sizeof(uint), false, signed,
                    ReadService(space), WriteService(space));
            private Dynarec.Value Read(PortableSpace space, Dynarec.Value index, bool word = false, bool signed = false)
            {
                Dynarec.Value address = Shl(index, word ? 1u : 2u);
                int before = Snapshot(false), after = Snapshot(true);
                return _builder.Emit(Dynarec.IrOp.LoadMemory, Dynarec.DataType.I32, address,
                    immediate: (ulong)before, high: (ulong)after,
                    auxiliary: _builder.AddMemoryAccess(Access(space, word, signed)));
            }
            private void Write(PortableSpace space, Dynarec.Value index, Dynarec.Value value, bool word = false)
            {
                Dynarec.Value address = Shl(index, word ? 1u : 2u);
                int before = Snapshot(false), after = Snapshot(true);
                _builder.Effect(Dynarec.IrOp.StoreMemory, address, value, Dynarec.Value.None,
                    immediate: (ulong)before, high: (ulong)after,
                    auxiliary: _builder.AddMemoryAccess(Access(space, word, false)));
            }
            private Dynarec.Value Clamp24(Dynarec.Value value)
            {
                Dynarec.Value lower = U(unchecked((uint)-0x800000));
                Dynarec.Value upper = U(0x7FFFFF);
                value = Choose(B(Dynarec.IrOp.LessSigned, value, lower), lower, value);
                return Choose(B(Dynarec.IrOp.LessSigned, upper, value), upper, value);
            }
            private Dynarec.Value CountLeadingZeros(Dynarec.Value value)
            {
                Dynarec.Value zero = Eq(value, U(0));
                Dynarec.Value count = U(0);
                for (uint shift = 16; shift != 0; shift >>= 1)
                {
                    Dynarec.Value below = B(Dynarec.IrOp.LessUnsigned, value, U(1u << (int)(32 - shift)));
                    count = Choose(below, Add(count, U(shift)), count);
                    value = Choose(below, Shl(value, shift), value);
                }
                return Add(count, zero);
            }
        }

        private static int ReadService(PortableSpace space) => ((int)space - 1) * PortableServiceStride;
        private static int WriteService(PortableSpace space) => ReadService(space) + 1;
    }
}
