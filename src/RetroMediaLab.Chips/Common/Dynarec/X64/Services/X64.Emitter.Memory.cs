namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class X64
{
    internal partial class Emitter
    {
        private void Memory(int field, X64.Register @base, int displacement)
        {
            int b = Encoded(@base) & 7;
            if (displacement == 0 && b != 5)
            {
                Byte(((field & 7) << 3) | b);
                if (b == 4) Byte(0x24);
                return;
            }
            bool shortDisplacement = displacement is >= -128 and <= 127;
            Byte((shortDisplacement ? 0x40 : 0x80) | ((field & 7) << 3) | b);
            if (b == 4) Byte(0x24);
            Integer(unchecked((uint)displacement), shortDisplacement ? 1 : 4);
        }
        public void Load(X64.Register @base, int displacement, X64.Register destination, X64.Width width)
        {
            Prefix(width, destination, @base, true);
            Byte(Sized(0x8a, width)); Memory(Encoded(destination), @base, displacement);
        }
        public void Store(X64.Register source, X64.Register @base, int displacement, X64.Width width)
        {
            Prefix(width, source, @base, true);
            Byte(Sized(0x88, width)); Memory(Encoded(source), @base, displacement);
        }
        public void StoreImmediate(int value, X64.Register @base, int displacement, X64.Width width)
        {
            Prefix(width, null, @base, true); Byte(Sized(0xc6, width)); Memory(0, @base, displacement);
            Integer(unchecked((uint)value), ImmediateBytes(width));
        }
        public void BinaryLoad(X64.Arithmetic operation, X64.Register @base, int displacement,
            X64.Register destination, X64.Width width)
        {
            Arithmetic(operation); Prefix(width, destination, @base, true);
            Byte(Sized(((int)operation << 3) | 2, width)); Memory(Encoded(destination), @base, displacement);
        }
        public void BinaryStore(X64.Arithmetic operation, X64.Register source,
            X64.Register @base, int displacement, X64.Width width)
        {
            Arithmetic(operation); Prefix(width, source, @base, true);
            Byte(Sized((int)operation << 3, width)); Memory(Encoded(source), @base, displacement);
        }
        public void BinaryMemoryImmediate(X64.Arithmetic operation, int value, X64.Register @base,
            int displacement, X64.Width width)
        {
            Arithmetic(operation); Prefix(width, null, @base, true);
            bool small = width is X64.Width.Dword or X64.Width.Qword && value is >= -128 and <= 127;
            Byte(small ? 0x83 : Sized(0x80, width)); Memory((int)operation, @base, displacement);
            Integer(unchecked((uint)value), small ? 1 : ImmediateBytes(width));
        }
        public void LoadExtend(X64.Register @base, int displacement, X64.Register destination,
            X64.Width sourceWidth, X64.Width destinationWidth, bool signed)
        {
            if (sourceWidth >= destinationWidth || destinationWidth > X64.Width.Qword)
                throw new ArgumentException("An extension must increase the operand width.");
            if (sourceWidth == X64.Width.Dword && !signed)
            {
                Load(@base, displacement, destination, X64.Width.Dword); return;
            }
            Prefix(destinationWidth, destination, @base, true);
            if (sourceWidth == X64.Width.Dword) Byte(0x63);
            else { Byte(0x0f); Byte((signed ? 0xbe : 0xb6) | (sourceWidth == X64.Width.Word ? 1 : 0)); }
            Memory(Encoded(destination), @base, displacement);
        }
        private void Indexed(int field, X64.Register @base, X64.Register index, byte scale, int displacement)
        {
            if (displacement == 0 && ((int)@base & 7) != 5)
            {
                Byte(((field & 7) << 3) | 4);
                Byte((scale << 6) | (((int)index & 7) << 3) | ((int)@base & 7));
                return;
            }
            bool small = displacement is >= -128 and <= 127;
            Byte((small ? 0x40 : 0x80) | ((field & 7) << 3) | 4);
            Byte((scale << 6) | (((int)index & 7) << 3) | ((int)@base & 7));
            Integer(unchecked((uint)displacement), small ? 1 : 4);
        }
        public void LoadIndexed(X64.Register @base, X64.Register index, byte scale, int displacement,
            X64.Register destination, X64.Width width)
        {
            if (scale > 3) throw new ArgumentOutOfRangeException(nameof(scale));
            Prefix(width, destination, @base, true, index); Byte(Sized(0x8a, width));
            Indexed(Encoded(destination), @base, index, scale, displacement);
        }
        public void StoreIndexed(X64.Register source, X64.Register @base, X64.Register index,
            byte scale, int displacement, X64.Width width)
        {
            if (scale > 3) throw new ArgumentOutOfRangeException(nameof(scale));
            Prefix(width, source, @base, true, index); Byte(Sized(0x88, width));
            Indexed(Encoded(source), @base, index, scale, displacement);
        }

        public void LoadExtendIndexed(X64.Register @base, X64.Register index, byte scale, int displacement,
            X64.Register destination, X64.Width sourceWidth, X64.Width destinationWidth, bool signed)
        {
            if (sourceWidth >= destinationWidth || destinationWidth > X64.Width.Qword)
                throw new ArgumentException("An extension must increase the operand width.");
            byte scaleBits = ScaleBits(scale);
            X64.Width encodedWidth = sourceWidth == X64.Width.Dword && !signed
                ? X64.Width.Dword : destinationWidth;
            Prefix(encodedWidth, destination, @base, memory: true, index);
            if (sourceWidth == X64.Width.Dword)
                Byte(signed ? 0x63 : 0x8b);
            else
            {
                Byte(0x0f);
                Byte((signed ? 0xbe : 0xb6) | (sourceWidth == X64.Width.Word ? 1 : 0));
            }
            int mode = displacement == 0 && (Encoded(@base) & 7) != 5 ? 0
                : displacement is >= sbyte.MinValue and <= sbyte.MaxValue ? 1 : 2;
            Byte((mode << 6) | ((Encoded(destination) & 7) << 3) | 4);
            Byte((scaleBits << 6) | ((Encoded(index) & 7) << 3) | (Encoded(@base) & 7));
            if (mode != 0)
                Integer(unchecked((uint)displacement), mode == 1 ? 1 : 4);
        }

        public void LoadAbsoluteIndexed(uint address, X64.Register index, byte scale,
            X64.Register destination, X64.Width width)
        {
            byte scaleBits = ScaleBits(scale);
            Prefix(width, destination, X64.Register.Rax, memory: true, index);
            Byte(Sized(0x8a, width));
            Byte(((Encoded(destination) & 7) << 3) | 4);
            Byte((scaleBits << 6) | ((Encoded(index) & 7) << 3) | 5);
            Integer(address, 4);
        }

        private static byte ScaleBits(byte scale) => scale switch
        {
            1 => 0,
            2 => 1,
            4 => 2,
            8 => 3,
            _ => throw new X64.EmitterException("bad scale")
        };

        public void LoadRipRelative(nuint codeStart, nuint address, X64.Register destination, X64.Width width)
        {
            Prefix(width, destination, X64.Register.Rax, memory: true);
            Byte(Sized(0x8a, width));
            RipRelative(Encoded(destination), codeStart, address);
        }

        public void StoreRipRelative(X64.Register source, nuint codeStart, nuint address, X64.Width width)
        {
            Prefix(width, source, X64.Register.Rax, memory: true);
            Byte(Sized(0x88, width));
            RipRelative(Encoded(source), codeStart, address);
        }

        private void RipRelative(int register, nuint codeStart, nuint address)
        {
            Byte(((register & 7) << 3) | 5);
            long displacement = unchecked((long)((ulong)address - (ulong)codeStart)) - Position - 4;
            Integer(NearDisplacement(displacement), 4);
        }

    }
}

internal static partial class X64
{
    internal partial class Emitter
    {
        public void SwapBytes(X64.Register register, X64.Width width)
        {
            if (width is not (X64.Width.Dword or X64.Width.Qword) || register > X64.Register.R15)
                throw new ArgumentOutOfRangeException(nameof(width));
            Prefix(width, null, register);
            Byte(X86.InstructionEncoding.Escape);
            Byte(X86.InstructionEncoding.ByteSwap |
                ((int)register & X86.InstructionEncoding.RegisterMask));
        }
    }
}
