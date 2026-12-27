using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    private static partial class WindowsX64Unwind
    {
        internal static byte[] EncodeX64(NativeImage image)
        {
            if (image.Layout.Target.Architecture != HostArchitecture.X64 ||
                image.PrologueBytes < 0 || image.PrologueBytes > byte.MaxValue)
                throw Errors.Create(ErrorCode.Unwind);
            var slots = new List<ushort>();
            int allocationBytes = 0, pushedBytes = 0;
            foreach (FrameAction action in image.Frame)
            {
                if (action.Kind == FrameActionKind.Allocate) allocationBytes = checked(allocationBytes + action.Bytes);
                if (action.Kind == FrameActionKind.PushGeneral) pushedBytes = checked(pushedBytes + action.Bytes);
            }
            if (checked(allocationBytes + pushedBytes) != image.StackBytes)
                throw Errors.Create(ErrorCode.Unwind);
            for (int i = image.Frame.Length - 1; i >= 0; i--)
            {
                FrameAction action = image.Frame[i];
                if ((uint)action.CodeOffset > (uint)image.PrologueBytes)
                    throw Errors.Create(ErrorCode.Unwind);
                switch (action.Kind)
                {
                    case FrameActionKind.PushGeneral:
                        if (action.Bytes != UnwindEncoding.GeneralScale) throw Errors.Create(ErrorCode.Unwind);
                        slots.Add(Pack(action.CodeOffset, UnwindEncoding.PushNonvolatile, action.Register));
                        break;
                    case FrameActionKind.Allocate:
                        int bytes = action.Bytes;
                        if (bytes <= 0 || bytes % UnwindEncoding.GeneralScale != 0)
                            throw Errors.Create(ErrorCode.Unwind);
                        if (bytes <= UnwindEncoding.SmallAllocationMaximum)
                            slots.Add(Pack(action.CodeOffset, UnwindEncoding.AllocateSmall,
                                bytes / UnwindEncoding.GeneralScale - 1));
                        else if (bytes / UnwindEncoding.GeneralScale <= ushort.MaxValue)
                        {
                            slots.Add(Pack(action.CodeOffset, UnwindEncoding.AllocateLarge, 0));
                            slots.Add((ushort)(bytes / UnwindEncoding.GeneralScale));
                        }
                        else
                        {
                            slots.Add(Pack(action.CodeOffset, UnwindEncoding.AllocateLarge, 1));
                            Dword(slots, checked((uint)bytes));
                        }
                        break;
                    case FrameActionKind.SaveVector:
                        int offset = action.StackOffset;
                        if (action.Bytes != UnwindEncoding.VectorScale || offset < 0 ||
                            offset % UnwindEncoding.VectorScale != 0 ||
                            offset > allocationBytes - UnwindEncoding.VectorScale)
                            throw Errors.Create(ErrorCode.Unwind);
                        if (offset / UnwindEncoding.VectorScale <= ushort.MaxValue)
                        {
                            slots.Add(Pack(action.CodeOffset, UnwindEncoding.SaveVector128, action.Register));
                            slots.Add((ushort)(offset / UnwindEncoding.VectorScale));
                        }
                        else
                        {
                            slots.Add(Pack(action.CodeOffset, UnwindEncoding.SaveVector128Far, action.Register));
                            Dword(slots, checked((uint)offset));
                        }
                        break;
                    default: throw Errors.Create(ErrorCode.Unwind);
                }
            }
            if (slots.Count > byte.MaxValue) throw Errors.Create(ErrorCode.Unwind);
            var buffer = new CodeBuffer();
            buffer.Byte(UnwindEncoding.WindowsVersion);
            buffer.Byte((byte)image.PrologueBytes);
            buffer.Byte((byte)slots.Count);
            buffer.Byte(0);
            foreach (ushort slot in slots) buffer.UInt16(slot);
            buffer.Align(UnwindEncoding.RecordAlignment);
            return buffer.Finish();
        }

        private static ushort Pack(int offset, int operation, int information)
        {
            if ((uint)offset > byte.MaxValue || (uint)information >= UnwindEncoding.RegisterCount)
                throw Errors.Create(ErrorCode.Unwind);
            return (ushort)(offset | (operation << UnwindEncoding.OperationShift) |
                (information << UnwindEncoding.InformationShift));
        }
        private static void Dword(List<ushort> slots, uint value)
        {
            slots.Add(unchecked((ushort)value));
            slots.Add((ushort)(value >> (sizeof(ushort) * Limits.ByteBits)));
        }

    }
}
