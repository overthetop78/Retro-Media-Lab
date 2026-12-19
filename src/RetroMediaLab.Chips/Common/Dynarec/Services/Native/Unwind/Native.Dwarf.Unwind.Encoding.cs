namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Native
{
    internal readonly record struct DwarfImage(byte[] Bytes, int FdeOffset);
    internal static partial class DwarfUnwindEncoding
    {
        private const byte CfaDef = 0x0c;
        private const byte CfaOffset = 0x0e;
        private const byte OffsetExtended = 0x05;
        private const byte RestoreExtended = 0x06;
        private const byte SameValue = 0x08;
        private const byte AdvanceBase = 0x40;
        private const byte Advance1 = 0x02;
        private const byte Advance2 = 0x03;
        private const byte Advance4 = 0x04;

        internal static DwarfImage Build(UnwindDefinition definition, nuint codeAddress)
        {
            definition.Validate();
            EntryLayout layout = definition.Layout;
            int word = layout.Target.Abi.PointerBytes;
            int sp = layout.Target.Architecture switch
            {
                Architecture.X86 => 4,
                Architecture.X64 => 7,
                Architecture.Arm64 => 31,
                _ => throw new PlatformNotSupportedException(AbiErrors.Platform)
            };
            int returnRegister = layout.Target.Architecture switch
            {
                Architecture.X86 => 8, Architecture.X64 => 16, Architecture.Arm64 => 30,
                _ => throw new PlatformNotSupportedException(AbiErrors.Platform)
            };
            var buffer = new CodeBuffer();
            buffer.WriteUInt32(0);
            buffer.WriteUInt32(0);
            buffer.WriteByte(1);
            buffer.WriteByte((byte)'z'); buffer.WriteByte((byte)'R'); buffer.WriteByte(0);
            Uleb(buffer, 1);
            buffer.WriteByte((byte)(-word & 0x7f));
            buffer.WriteByte((byte)returnRegister);
            Uleb(buffer, 1);
            buffer.WriteByte(0);
            buffer.WriteByte(CfaDef); Uleb(buffer, (ulong)sp); Uleb(buffer, (ulong)layout.Target.Abi.ReturnAddressBytes);
            foreach (SavedRegister saved in layout.Saved)
            {
                buffer.WriteByte(SameValue);
                Uleb(buffer, (ulong)saved.DwarfRegister);
            }
            if (layout.Target.Architecture != Architecture.Arm64)
                WriteSaved(buffer, returnRegister, word, word);
            Pad(buffer, word);
            buffer.PatchUInt32(0, checked((uint)buffer.Length - sizeof(uint)));

            int fde = buffer.Length;
            buffer.WriteUInt32(0);
            buffer.WriteUInt32(checked((uint)fde + sizeof(uint)));
            Pointer(buffer, codeAddress, word);
            Pointer(buffer, checked((nuint)definition.CodeBytes), word);
            Uleb(buffer, 0);
            if (definition.Shape == CodeShape.Body)
            {
                buffer.WriteByte(CfaOffset); Uleb(buffer, (ulong)layout.FrameBytes);
                foreach (SavedRegister saved in layout.Saved)
                    WriteSaved(buffer, saved.DwarfRegister, saved.CfaOffset, word);
            }
            else WriteActions(buffer, definition, word);
            Pad(buffer, word);
            buffer.PatchUInt32(fde, checked((uint)(buffer.Length - fde - sizeof(uint))));
            buffer.WriteUInt32(0);
            return new(buffer.ToArray(), fde);
        }

        private static void Uleb(CodeBuffer buffer, ulong value)
        {
            do
            {
                byte part = (byte)(value & 0x7f);
                value >>= 7;
                buffer.WriteByte(value == 0 ? part : (byte)(part | 0x80));
            } while (value != 0);
        }
        private static void Pad(CodeBuffer buffer, int alignment)
        {
            while (buffer.Length % alignment != 0) buffer.WriteByte(0);
        }
        private static void Pointer(CodeBuffer buffer, nuint value, int bytes)
        {
            if (bytes == sizeof(ulong)) buffer.WriteUInt64(value);
            else buffer.WriteUInt32(checked((uint)value));
        }
        private static void WriteSaved(CodeBuffer buffer, int register, int offset, int word)
        {
            if (offset < 0 || offset % word != 0) throw new ArgumentException(MappingErrors.Unwind);
            buffer.WriteByte(OffsetExtended);
            Uleb(buffer, checked((ulong)register));
            Uleb(buffer, checked((ulong)(offset / word)));
        }
    }
}

internal static partial class Native
{
    internal static partial class DwarfUnwindEncoding
    {
        private static void WriteActions(CodeBuffer buffer, UnwindDefinition definition, int word)
        {
            int previous = 0;
            int cfa = definition.Layout.Target.Abi.ReturnAddressBytes;
            foreach (FrameAction action in definition.Actions)
            {
                Advance(buffer, action.CodeOffset - previous);
                previous = action.CodeOffset;
                switch (action.Kind)
                {
                    case FrameActionKind.PushGeneral:
                        cfa = checked(cfa + action.Bytes);
                        SetCfaOffset(buffer, cfa);
                        Save(buffer, definition.Layout, action.Register, false, word);
                        break;
                    case FrameActionKind.PopGeneral:
                        Restore(buffer, definition.Layout, action.Register, false);
                        cfa = checked(cfa - action.Bytes);
                        SetCfaOffset(buffer, cfa);
                        break;
                    case FrameActionKind.AllocateStack:
                        cfa = checked(cfa + action.Bytes);
                        SetCfaOffset(buffer, cfa);
                        break;
                    case FrameActionKind.ReleaseStack:
                        cfa = checked(cfa - action.Bytes);
                        SetCfaOffset(buffer, cfa);
                        break;
                    case FrameActionKind.SaveGeneral:
                        Save(buffer, definition.Layout, action.Register, false, word);
                        break;
                    case FrameActionKind.SaveVector:
                        Save(buffer, definition.Layout, action.Register, true, word);
                        break;
                    case FrameActionKind.RestoreGeneral:
                        Restore(buffer, definition.Layout, action.Register, false);
                        break;
                    case FrameActionKind.RestoreVector:
                        Restore(buffer, definition.Layout, action.Register, true);
                        break;
                    case FrameActionKind.SetFramePointer:
                        break;
                    default:
                        throw new ArgumentException(MappingErrors.Unwind);
                }
            }
        }

        private static SavedRegister Find(EntryLayout layout, int register, bool vector)
        {
            foreach (SavedRegister saved in layout.Saved)
                if (saved.Register == register && saved.Vector == vector) return saved;
            throw new ArgumentException(MappingErrors.Unwind);
        }
        private static void Save(CodeBuffer buffer, EntryLayout layout, int register, bool vector, int word)
        {
            SavedRegister saved = Find(layout, register, vector);
            WriteSaved(buffer, saved.DwarfRegister, saved.CfaOffset, word);
        }
        private static void Restore(CodeBuffer buffer, EntryLayout layout, int register, bool vector)
        {
            SavedRegister saved = Find(layout, register, vector);
            buffer.WriteByte(RestoreExtended);
            Uleb(buffer, checked((ulong)saved.DwarfRegister));
        }
        private static void SetCfaOffset(CodeBuffer buffer, int bytes)
        {
            if (bytes < 0) throw new ArgumentException(MappingErrors.Unwind);
            buffer.WriteByte(CfaOffset); Uleb(buffer, (ulong)bytes);
        }
        private static void Advance(CodeBuffer buffer, int bytes)
        {
            if (bytes < 0) throw new ArgumentException(MappingErrors.Unwind);
            if (bytes == 0) return;
            if (bytes < 64) buffer.WriteByte((byte)(AdvanceBase | bytes));
            else if (bytes <= byte.MaxValue)
            {
                buffer.WriteByte(Advance1); buffer.WriteByte((byte)bytes);
            }
            else if (bytes <= ushort.MaxValue)
            {
                buffer.WriteByte(Advance2); buffer.WriteUInt16((ushort)bytes);
            }
            else
            {
                buffer.WriteByte(Advance4); buffer.WriteUInt32((uint)bytes);
            }
        }
    }
}
