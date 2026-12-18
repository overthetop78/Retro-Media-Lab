namespace RetroMediaLab.Chips.Common.Dynarec;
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
