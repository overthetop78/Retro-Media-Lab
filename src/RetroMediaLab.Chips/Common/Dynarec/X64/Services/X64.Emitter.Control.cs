namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class X64
{
    internal partial class Emitter
    {
        private static void Condition(X64.Condition condition)
        {
            if (condition > X64.Condition.Greater) throw new ArgumentOutOfRangeException(nameof(condition));
        }
        public void SetCondition(X64.Condition condition, X64.Register destination)
        {
            Condition(condition); Prefix(X64.Width.Byte, null, destination);
            Byte(0x0f); Byte(0x90 | (int)condition); Byte(0xc0 | (Encoded(destination) & 7));
        }
        public void SetMemoryCondition(X64.Condition condition, X64.Register @base, int displacement)
        {
            Condition(condition); Prefix(X64.Width.Byte, null, @base, true);
            Byte(0x0f); Byte(0x90 | (int)condition); Memory(0, @base, displacement);
        }
        public void Jump(int targetOffset, X64.Condition? condition = null)
        {
            if (condition is { } cc) Condition(cc);
            long displacement = (long)targetOffset - (Position + 2);
            if (displacement is >= -128 and <= 127)
            {
                Byte(condition is { } shortCc ? 0x70 | (int)shortCc : 0xeb); Byte((int)displacement);
            }
            else
            {
                int length = condition is null ? 5 : 6;
                int relative = checked((int)((long)targetOffset - (Position + length)));
                if (condition is { } nearCc) { Byte(0x0f); Byte(0x80 | (int)nearCc); }
                else Byte(0xe9);
                Integer(unchecked((uint)relative), 4);
            }
        }
        public int ReserveJump(X64.Condition? condition = null)
        {
            if (condition is { } cc) { Condition(cc); Byte(0x0f); Byte(0x80 | (int)cc); }
            else Byte(0xe9);
            int displacementOffset = Position; Integer(0, 4); return displacementOffset;
        }
        public void PatchJump(int displacementOffset, int targetOffset)
        {
            if (displacementOffset < 1 || displacementOffset > Position - 4)
                throw new ArgumentOutOfRangeException(nameof(displacementOffset));
            uint displacement = unchecked((uint)checked((int)((long)targetOffset - (displacementOffset + 4))));
            for (int i = 0; i < 4; i++) _code[displacementOffset + i] = (byte)(displacement >> (i * 8));
        }

        public int ReserveShortJump(X64.Condition? condition = null)
        {
            if (condition is { } cc)
                Condition(cc);
            Byte(condition is { } shortCondition ? 0x70 | (int)shortCondition : 0xeb);
            int displacementOffset = Position;
            Byte(0);
            return displacementOffset;
        }

        public void PatchShortJump(int displacementOffset, int targetOffset)
        {
            long displacement = (long)targetOffset - (displacementOffset + 1L);
            _code[displacementOffset] = unchecked((byte)ShortDisplacement(displacement));
        }

        public void JumpShort(int targetOffset, X64.Condition? condition = null)
        {
            if (condition is { } cc)
                Condition(cc);
            int displacement = ShortDisplacement((long)targetOffset - (Position + 2L));
            Byte(condition is { } shortCondition ? 0x70 | (int)shortCondition : 0xeb);
            Byte(displacement);
        }

        private static int ShortDisplacement(long displacement)
        {
            if (displacement is < sbyte.MinValue or > sbyte.MaxValue)
                throw new X64.EmitterException("label is too far");
            return (int)displacement;
        }

        private static uint NearDisplacement(long displacement)
        {
            if (displacement is < int.MinValue or > int.MaxValue)
                throw new X64.EmitterException("offset is too big");
            return unchecked((uint)displacement);
        }

        public void CallRelativeAddress(nuint codeStart, nuint target)
        {
            long displacement = unchecked((long)((ulong)target - (ulong)codeStart)) - Position;
            uint offset = NearDisplacement(displacement - 5);
            Byte(0xe8);
            Integer(offset, 4);
        }

        public void JumpRelativeAddress(nuint codeStart, nuint target, X64.Condition? condition = null)
        {
            if (condition is { } cc)
                Condition(cc);

            long displacement = unchecked((long)((ulong)target - (ulong)codeStart)) - Position;
            if (displacement - 2 is >= sbyte.MinValue and <= sbyte.MaxValue)
            {
                Byte(condition is { } shortCondition ? 0x70 | (int)shortCondition : 0xeb);
                Byte((int)(displacement - 2));
                return;
            }

            uint offset = NearDisplacement(displacement - (condition is null ? 5 : 6));
            if (condition is { } nearCondition)
            {
                Byte(0x0f);
                Byte(0x80 | (int)nearCondition);
            }
            else
            {
                Byte(0xe9);
            }
            Integer(offset, 4);
        }

        public void CallRelative(int targetOffset)
        {
            int displacement = checked((int)((long)targetOffset - (Position + 5)));
            Byte(0xe8); Integer(unchecked((uint)displacement), 4);
        }
        public void CallRegister(X64.Register target) => IndirectControl(target, 2);
        public void CallMemory(X64.Register @base, int displacement)
        {
            Prefix(X64.Width.Dword, null, @base, memory: true);
            Byte(0xff);
            int encodedBase = Encoded(@base) & 7;
            if (displacement != 0 || encodedBase == 5)
            {
                Memory(2, @base, displacement);
                return;
            }

            Byte(0x10 | encodedBase);
            if (encodedBase == 4)
                Byte(0x24);
        }
        public void JumpRegister(X64.Register target) => IndirectControl(target, 4);
        private void IndirectControl(X64.Register target, int operation)
        {
            Register(target);
            if (High(target)) throw new ArgumentException("A control target requires a full register.", nameof(target));
            if ((int)target >= 8) Byte(0x41);
            Byte(0xff); Byte(0xc0 | (operation << 3) | ((int)target & 7));
        }
        public void Push(X64.Register register) { Stack(register, 0x50); StackBytes += 8; }
        public void Pop(X64.Register register) { Stack(register, 0x58); StackBytes -= 8; }
        public void PushFlags() { Byte(0x9c); StackBytes += 8; }
        public void PopFlags() { Byte(0x9d); StackBytes -= 8; }
        public void AllocateStack(int bytes)
        {
            BinaryImmediate(X64.Arithmetic.Subtract, bytes, X64.Register.Rsp, X64.Width.Qword); StackBytes += bytes;
        }
        public void ReleaseStack(int bytes)
        {
            BinaryImmediate(X64.Arithmetic.Add, bytes, X64.Register.Rsp, X64.Width.Qword); StackBytes -= bytes;
        }
        private void Stack(X64.Register register, int opcode)
        {
            Register(register);
            if (High(register)) throw new ArgumentException("A stack operand requires a full register.", nameof(register));
            if ((int)register >= 8) Byte(0x41);
            Byte(opcode | ((int)register & 7));
        }
        public void Return() => Byte(0xc3);

    }
}

internal static partial class X64
{
    internal sealed class EmitterException(string message) : Exception(message)
    {
    }
}
