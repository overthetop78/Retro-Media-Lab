using System.Runtime.InteropServices;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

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
            private readonly J.Builder _b;
            internal PortableEmitter()
                => _b = new J.Builder(new J.Key(0, 0, 0), Marshal.SizeOf<PortableContext>(), false);
            private static int Offset(string name) => Marshal.OffsetOf<PortableContext>(name).ToInt32();
            private J.Value U(uint value) => _b.Constant(value);
            private J.Value State(string name) => _b.LoadState(Offset(name), J.IrType.I32);
            private void State(string name, J.Value value) => _b.StoreState(Offset(name), value);
            private J.Value B(J.IrOp operation, J.Value left, J.Value right)
                => _b.Binary(operation, left, right, J.IrType.I32);
            private J.Value Add(J.Value left, J.Value right) => B(J.IrOp.Add, left, right);
            private J.Value And(J.Value value, uint mask) => B(J.IrOp.And, value, U(mask));
            private J.Value Or(J.Value left, J.Value right) => B(J.IrOp.Or, left, right);
            private J.Value Xor(J.Value left, J.Value right) => B(J.IrOp.Xor, left, right);
            private J.Value Shl(J.Value value, uint bits) => B(J.IrOp.ShiftLeft, value, U(bits));
            private J.Value Shr(J.Value value, uint bits) => B(J.IrOp.ShiftRight, value, U(bits));
            private J.Value Sar(J.Value value, uint bits) => B(J.IrOp.ShiftArithmetic, value, U(bits));
            private J.Value Eq(J.Value left, J.Value right) => B(J.IrOp.Equal, left, right);
            private J.Value NotZero(J.Value value) => Eq(Eq(value, U(0)), U(0));
            private J.Value Sign(J.Value value, uint bits) => Sar(Shl(value, 32 - bits), 32 - bits);
            private J.Value Word(J.Value value) => And(value, ushort.MaxValue);

            private J.Value Read(PortableSpace space, J.Value index, bool word = false, bool signed = false)
                => _b.Read(Shl(index, word ? 1u : 2u), J.IrType.I32,
                    new J.Access((ulong)space, word ? sizeof(ushort) : sizeof(uint),
                        word ? sizeof(ushort) : sizeof(uint), J.ByteOrder.Little, signed));
            private void Write(PortableSpace space, J.Value index, J.Value value, bool word = false)
                => _b.Write(Shl(index, word ? 1u : 2u), value,
                    new J.Access((ulong)space, word ? sizeof(ushort) : sizeof(uint),
                        word ? sizeof(ushort) : sizeof(uint), J.ByteOrder.Little, false));

            private J.Value Clamp24(J.Value value)
            {
                J.Value lower = U(unchecked((uint)-0x800000));
                J.Value upper = U(0x7FFFFF);
                value = _b.Choose(B(J.IrOp.LessSigned, value, lower), lower, value);
                return _b.Choose(B(J.IrOp.LessSigned, upper, value), upper, value);
            }
        }
    }
}
