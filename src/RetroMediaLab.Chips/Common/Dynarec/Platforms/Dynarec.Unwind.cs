using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{
    internal static class WindowsUnwind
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

        [StructLayout(LayoutKind.Sequential)]
        private struct RuntimeFunction
        {
            internal uint Begin;
            internal uint End;
            internal uint Unwind;
        }

        internal sealed class Registration : IDisposable
        {
            private RuntimeFunction* _table;
            private bool _registered;
            private Registration() { }

            internal static Registration RegisterX64(nint code, int codeBytes, int unwindOffset)
            {
                if (!OperatingSystem.IsWindows() || HostTarget.Current.Architecture != HostArchitecture.X64 ||
                    code == 0 || codeBytes <= 0 || unwindOffset < codeBytes ||
                    unwindOffset % UnwindEncoding.RecordAlignment != 0)
                    throw Errors.Create(ErrorCode.Unwind);
                var registration = new Registration();
                try
                {
                    registration._table = (RuntimeFunction*)NativeMemory.AllocZeroed((nuint)sizeof(RuntimeFunction));
                    if (registration._table == null) throw new OutOfMemoryException();
                    *registration._table = new() { Begin = 0, End = (uint)codeBytes, Unwind = (uint)unwindOffset };
                    if (!RtlAddFunctionTable((nint)registration._table, UnwindEncoding.SingleFunction,
                        unchecked((ulong)(nuint)code))) throw Errors.Create(ErrorCode.Unwind);
                    registration._registered = true;
                    return registration;
                }
                catch
                {
                    registration.Dispose();
                    throw;
                }
            }

            public void Dispose()
            {
                if (_table == null) return;
                if (_registered)
                {
                    if (!RtlDeleteFunctionTable((nint)_table)) throw Errors.Create(ErrorCode.Unwind);
                    _registered = false;
                }
                NativeMemory.Free(_table);
                _table = null;
            }
        }

        [DllImport(PlatformConstants.WindowsLibrary)]
        [return: MarshalAs(UnmanagedType.U1)]
        private static extern bool RtlAddFunctionTable(nint table, uint count, ulong imageBase);
        [DllImport(PlatformConstants.WindowsLibrary)]
        [return: MarshalAs(UnmanagedType.U1)]
        private static extern bool RtlDeleteFunctionTable(nint table);
    }
    internal readonly record struct DwarfData(byte[] Bytes, int FdeOffset);

    internal static class DwarfUnwind
    {
        internal static DwarfData Encode(NativeImage image, nuint address)
        {
            if (address == 0 || image.Bytes <= 0) throw Errors.Create(ErrorCode.Unwind);
            HostArchitecture architecture = image.Layout.Target.Architecture;
            int word = architecture == HostArchitecture.X86 ? sizeof(uint) : sizeof(ulong);
            int stack = architecture == HostArchitecture.Arm64 ? Limits.Arm64StackRegister : Limits.X86StackRegister;
            int returnBytes = architecture == HostArchitecture.Arm64 ? 0 : word;
            int returnRegister = architecture switch
            {
                HostArchitecture.X86 => UnwindEncoding.X86Return,
                HostArchitecture.X64 => UnwindEncoding.X64Return,
                HostArchitecture.Arm64 => Limits.Arm64LinkRegister,
                _ => throw Errors.Create(ErrorCode.Unwind)
            };
            var buffer = new CodeBuffer();
            buffer.UInt32(0); buffer.UInt32(0);
            buffer.Byte(UnwindEncoding.CieVersion);
            foreach (byte value in UnwindEncoding.CieAugmentation) buffer.Byte(value);
            Uleb(buffer, 1);
            Sleb(buffer, -word);
            buffer.Byte((byte)returnRegister);
            Uleb(buffer, 1);
            buffer.Byte(UnwindEncoding.AbsolutePointer);
            Cfa(stack, returnBytes);
            var saved = new HashSet<int>();
            foreach (FrameAction action in image.Frame)
            {
                if (action.Kind is FrameActionKind.PushGeneral or FrameActionKind.PushPairGeneral)
                    Initial(action.Register, false);
                if (action.Kind == FrameActionKind.PushPairGeneral) Initial(action.OtherRegister, false);
                if (action.Kind is FrameActionKind.SaveVector or FrameActionKind.SaveVectorPair)
                    Initial(action.Register, true);
                if (action.Kind == FrameActionKind.SaveVectorPair) Initial(action.OtherRegister, true);
            }
            if (returnBytes != 0) SaveDwarf(returnRegister, returnBytes);
            else if (saved.Add(returnRegister))
            {
                buffer.Byte(UnwindEncoding.SameValue); Uleb(buffer, (ulong)returnRegister);
            }
            buffer.Align(word);
            buffer.PatchUInt32(0, checked((uint)(buffer.Position - sizeof(uint))));
            int fde = buffer.Position;
            buffer.UInt32(0);
            buffer.UInt32(checked((uint)(fde + sizeof(uint))));
            Pointer(address);
            Pointer(checked((nuint)image.Bytes));
            Uleb(buffer, 0);
            int previous = 0;
            int depth = returnBytes;
            int cfa = stack;
            foreach (FrameAction action in image.Frame) Apply(action);
            foreach (FrameAction action in image.Epilogue) Apply(action);
            buffer.Align(word);
            buffer.PatchUInt32(fde, checked((uint)(buffer.Position - fde - sizeof(uint))));
            buffer.UInt32(0);
            return new(buffer.Finish(), fde);

            void Initial(int register, bool vector)
            {
                int number = Register(architecture, register, vector);
                if (!saved.Add(number)) return;
                buffer.Byte(UnwindEncoding.SameValue); Uleb(buffer, (ulong)number);
            }
            void Pointer(nuint value)
            {
                if (word == sizeof(ulong)) buffer.UInt64((ulong)value);
                else buffer.UInt32(checked((uint)value));
            }
            void Cfa(int register, int offset)
            {
                if (offset < 0) throw Errors.Create(ErrorCode.Unwind);
                buffer.Byte(UnwindEncoding.DefineCfa);
                Uleb(buffer, (ulong)Register(architecture, register, false));
                Uleb(buffer, (ulong)offset);
            }
            void SaveDwarf(int register, int offset)
            {
                if (offset < 0 || offset % word != 0) throw Errors.Create(ErrorCode.Unwind);
                buffer.Byte(UnwindEncoding.SavedRegister);
                Uleb(buffer, (ulong)register);
                Uleb(buffer, (ulong)(offset / word));
            }
            void Save(int register, bool vector, int offset)
                => SaveDwarf(Register(architecture, register, vector), offset);
            void Restore(int register, bool vector)
            {
                buffer.Byte(UnwindEncoding.RestoreRegister);
                Uleb(buffer, (ulong)Register(architecture, register, vector));
            }
            void Apply(FrameAction action)
            {
                if (action.CodeOffset < previous || action.CodeOffset >= image.Bytes)
                    throw Errors.Create(ErrorCode.Unwind);
                Advance(buffer, action.CodeOffset - previous);
                previous = action.CodeOffset;
                switch (action.Kind)
                {
                    case FrameActionKind.PushGeneral:
                        depth = checked(depth + action.Bytes);
                        if (cfa == stack) Cfa(stack, depth);
                        Save(action.Register, false, depth);
                        break;
                    case FrameActionKind.PushPairGeneral:
                        depth = checked(depth + action.Bytes);
                        if (cfa == stack) Cfa(stack, depth);
                        Save(action.Register, false, depth);
                        Save(action.OtherRegister, false, checked(depth - word));
                        break;
                    case FrameActionKind.Allocate:
                        depth = checked(depth + action.Bytes);
                        if (cfa == stack) Cfa(stack, depth);
                        break;
                    case FrameActionKind.SetFrame:
                        cfa = action.Register;
                        Cfa(cfa, depth);
                        break;
                    case FrameActionKind.SaveVector:
                        Save(action.Register, true, checked(depth - action.StackOffset));
                        break;
                    case FrameActionKind.SaveVectorPair:
                        Save(action.Register, true, checked(depth - action.StackOffset));
                        Save(action.OtherRegister, true, checked(depth - action.StackOffset - word));
                        break;
                    case FrameActionKind.RestoreGeneral: Restore(action.Register, false); break;
                    case FrameActionKind.RestoreVector: Restore(action.Register, true); break;
                    case FrameActionKind.RestoreVectorPair:
                        Restore(action.Register, true); Restore(action.OtherRegister, true);
                        break;
                    case FrameActionKind.Release:
                        depth = checked(depth - action.Bytes);
                        if (cfa == stack) Cfa(stack, depth);
                        break;
                    case FrameActionKind.SetStackFromFrame:
                        depth = action.StackOffset;
                        cfa = stack;
                        Cfa(stack, depth);
                        break;
                    case FrameActionKind.PopGeneral:
                        Restore(action.Register, false);
                        depth = checked(depth - action.Bytes);
                        if (cfa == stack) Cfa(stack, depth);
                        break;
                    case FrameActionKind.PopPairGeneral:
                        Restore(action.Register, false); Restore(action.OtherRegister, false);
                        depth = checked(depth - action.Bytes);
                        if (cfa == action.Register || cfa == action.OtherRegister) cfa = stack;
                        if (cfa == stack) Cfa(stack, depth);
                        break;
                    default: throw Errors.Create(ErrorCode.Unwind);
                }
            }
        }

        private static int Register(HostArchitecture architecture, int register, bool vector)
        {
            if (register < 0) throw Errors.Create(ErrorCode.Unwind);
            if (vector) return architecture switch
            {
                HostArchitecture.X86 when register < IntelEncoding.RegisterLimit32 => UnwindEncoding.X86VectorBase + register,
                HostArchitecture.X64 when register < IntelEncoding.RegisterLimit64 => UnwindEncoding.X64VectorBase + register,
                HostArchitecture.Arm64 when register <= ArmEncoding.RegisterMask => UnwindEncoding.ArmVectorBase + register,
                _ => throw Errors.Create(ErrorCode.Unwind)
            };
            return architecture switch
            {
                HostArchitecture.X86 when register < IntelEncoding.RegisterLimit32 => register,
                HostArchitecture.X64 when register < IntelEncoding.RegisterLimit64 => UnwindEncoding.X64DwarfRegisters[register],
                HostArchitecture.Arm64 when register <= ArmEncoding.RegisterMask => register,
                _ => throw Errors.Create(ErrorCode.Unwind)
            };
        }

        private static void Uleb(CodeBuffer buffer, ulong value)
        {
            do
            {
                byte part = (byte)(value & UnwindEncoding.LebMask);
                value >>= UnwindEncoding.LebShift;
                buffer.Byte(value == 0 ? part : (byte)(part | UnwindEncoding.LebContinuation));
            } while (value != 0);
        }
        private static void Sleb(CodeBuffer buffer, long value)
        {
            bool more;
            do
            {
                byte part = (byte)(value & UnwindEncoding.LebMask);
                value >>= UnwindEncoding.LebShift;
                more = !((value == 0 && (part & UnwindEncoding.LebSign) == 0) ||
                    (value == -1 && (part & UnwindEncoding.LebSign) != 0));
                buffer.Byte(more ? (byte)(part | UnwindEncoding.LebContinuation) : part);
            } while (more);
        }
        private static void Advance(CodeBuffer buffer, int bytes)
        {
            if (bytes == 0) return;
            if (bytes < UnwindEncoding.CompactAdvanceLimit) buffer.Byte((byte)(UnwindEncoding.AdvanceBase | bytes));
            else if (bytes <= byte.MaxValue) { buffer.Byte(UnwindEncoding.Advance1); buffer.Byte((byte)bytes); }
            else if (bytes <= ushort.MaxValue) { buffer.Byte(UnwindEncoding.Advance2); buffer.UInt16((ushort)bytes); }
            else { buffer.Byte(UnwindEncoding.Advance4); buffer.UInt32((uint)bytes); }
        }

        internal sealed class Registration : IDisposable
        {
            private readonly object _gate = new();
            private nint _storage;
            private nint _registered;
            private readonly bool _darwin;

            internal Registration(DwarfData data)
            {
                _darwin = OperatingSystem.IsMacOS();
                if (!_darwin && !OperatingSystem.IsLinux()) throw Errors.Create(ErrorCode.Target);
                if (data.Bytes.Length == 0 || (uint)data.FdeOffset >= (uint)data.Bytes.Length)
                    throw Errors.Create(ErrorCode.Unwind);
                nint storage = (nint)NativeMemory.Alloc((nuint)data.Bytes.Length);
                if (storage == 0) throw new OutOfMemoryException();
                bool adopted = false;
                try
                {
                    data.Bytes.AsSpan().CopyTo(new Span<byte>((void*)storage, data.Bytes.Length));
                    nint registered = _darwin ? storage + data.FdeOffset : storage;
                    if (_darwin) DarwinRegister(registered); else LinuxRegister(registered);
                    _storage = storage; _registered = registered;
                    adopted = true;
                }
                finally { if (!adopted) NativeMemory.Free((void*)storage); }
            }

            public void Dispose()
            {
                lock (_gate)
                {
                    if (_storage == 0) return;
                    if (_darwin) DarwinDeregister(_registered); else LinuxDeregister(_registered);
                    NativeMemory.Free((void*)_storage);
                    _storage = 0; _registered = 0;
                }
            }
            [DllImport(PlatformConstants.LibGcc, EntryPoint = PlatformConstants.RegisterFrame)]
            private static extern void LinuxRegister(nint address);
            [DllImport(PlatformConstants.LibGcc, EntryPoint = PlatformConstants.DeregisterFrame)]
            private static extern void LinuxDeregister(nint address);
            [DllImport(PlatformConstants.DarwinLibrary, EntryPoint = PlatformConstants.RegisterFrame)]
            private static extern void DarwinRegister(nint address);
            [DllImport(PlatformConstants.DarwinLibrary, EntryPoint = PlatformConstants.DeregisterFrame)]
            private static extern void DarwinDeregister(nint address);
        }
    }

    internal static class WindowsArmUnwind
    {
        internal static byte[] Encode(NativeImage image)
        {
            if (image.Layout.Target.Architecture != HostArchitecture.Arm64 || image.Bytes <= 0 ||
                image.Bytes % ArmEncoding.InstructionBytes != 0 ||
                image.Bytes / ArmEncoding.InstructionBytes > ArmUnwindEncoding.MaximumFunctionWords)
                throw Errors.Create(ErrorCode.Unwind);
            var codes = new CodeBuffer();
            if (image.PrologueBytes == 0)
            {
                // No physical prolog in a linked region: describe its inherited frame.
                codes.Byte(ArmUnwindEncoding.EndChain);
                for (int i = image.Frame.Length - 1; i >= 0; i--) Action(codes, image.Frame[i]);
            }
            else
            {
                int next = image.PrologueBytes;
                for (int i = image.Frame.Length - 1; i >= 0; i--)
                {
                    FrameAction action = image.Frame[i];
                    if (action.CodeOffset <= 0 || action.CodeOffset > next ||
                        action.CodeOffset % ArmEncoding.InstructionBytes != 0) throw Errors.Create(ErrorCode.Unwind);
                    while (next > action.CodeOffset)
                    { codes.Byte(ArmUnwindEncoding.Nop); next -= ArmEncoding.InstructionBytes; }
                    Action(codes, action); next -= ArmEncoding.InstructionBytes;
                }
                while (next > 0) { codes.Byte(ArmUnwindEncoding.Nop); next -= ArmEncoding.InstructionBytes; }
            }
            codes.Byte(ArmUnwindEncoding.End);
            int epilogIndex = codes.Position;
            bool epilog = image.EpilogueOffset >= 0;
            if (epilog)
            {
                if (image.EpilogueOffset % ArmEncoding.InstructionBytes != 0 || image.EpilogueOffset >= image.Bytes ||
                    epilogIndex > ArmUnwindEncoding.MaximumEpilogIndex) throw Errors.Create(ErrorCode.Unwind);
                int next = image.EpilogueOffset + ArmEncoding.InstructionBytes;
                foreach (FrameAction action in image.Epilogue)
                {
                    if (action.CodeOffset < next || action.CodeOffset % ArmEncoding.InstructionBytes != 0)
                        throw Errors.Create(ErrorCode.Unwind);
                    while (next < action.CodeOffset)
                    { codes.Byte(ArmUnwindEncoding.Nop); next += ArmEncoding.InstructionBytes; }
                    Action(codes, action); next += ArmEncoding.InstructionBytes;
                }
                // RET is the final instruction of the entry image.
                while (next < image.Bytes)
                { codes.Byte(ArmUnwindEncoding.Nop); next += ArmEncoding.InstructionBytes; }
                if (next != image.Bytes) throw Errors.Create(ErrorCode.Unwind);
                codes.Byte(ArmUnwindEncoding.End);
            }
            codes.Align(UnwindEncoding.RecordAlignment);
            byte[] operations = codes.Finish();
            int words = operations.Length / UnwindEncoding.RecordAlignment;
            if (words > ArmUnwindEncoding.MaximumExtendedCodeWords) throw Errors.Create(ErrorCode.Unwind);
            bool extended = words > ArmUnwindEncoding.MaximumInlineCodeWords;
            var data = new CodeBuffer();
            uint header = checked((uint)(image.Bytes / ArmEncoding.InstructionBytes));
            if (!extended)
                header |= ((epilog ? 1u : 0u) << ArmUnwindEncoding.EpilogCountShift) |
                    ((uint)words << ArmUnwindEncoding.CodeWordsShift);
            data.UInt32(header);
            if (extended)
                data.UInt32((epilog ? 1u : 0u) | ((uint)words << ArmUnwindEncoding.ExtendedCodeWordsShift));
            if (epilog)
                data.UInt32((uint)(image.EpilogueOffset / ArmEncoding.InstructionBytes) |
                    ((uint)epilogIndex << ArmUnwindEncoding.EpilogCountShift));
            foreach (byte value in operations) data.Byte(value);
            return data.Finish();
        }

        private static void Action(CodeBuffer data, FrameAction action)
        {
            switch (action.Kind)
            {
                case FrameActionKind.SetFrame:
                    if (action.Register != Limits.Arm64FrameRegister || action.StackOffset != 0)
                        throw Errors.Create(ErrorCode.Unwind);
                    data.Byte(ArmUnwindEncoding.SetFrame); return;
                case FrameActionKind.PushPairGeneral:
                case FrameActionKind.PopPairGeneral:
                    if (action.Bytes != Limits.StackAlignment || action.OtherRegister != action.Register + 1)
                        throw Errors.Create(ErrorCode.Unwind);
                    if (action.Register == Limits.Arm64FrameRegister)
                        data.Byte((byte)(ArmUnwindEncoding.SaveFpLrPre |
                            (action.Bytes / sizeof(ulong) - 1)));
                    else
                    {
                        if (action.Register < ArmUnwindEncoding.FirstInteger || action.Register > ArmUnwindEncoding.LastIntegerPair)
                            throw Errors.Create(ErrorCode.Unwind);
                        int register = action.Register - ArmUnwindEncoding.FirstInteger;
                        data.Byte((byte)(ArmUnwindEncoding.SaveIntegerPairPre | (register >> ArmUnwindEncoding.RegisterHighShift)));
                        data.Byte((byte)(((register & ArmUnwindEncoding.RegisterLowMask) << ArmUnwindEncoding.RegisterLowShift) |
                            (action.Bytes / sizeof(ulong) - 1)));
                    }
                    return;
                case FrameActionKind.SaveVectorPair:
                case FrameActionKind.RestoreVectorPair:
                    if (action.Bytes != Limits.StackAlignment || action.OtherRegister != action.Register + 1 ||
                        action.Register < ArmUnwindEncoding.FirstVector || action.Register > ArmUnwindEncoding.LastVectorPair ||
                        action.StackOffset < 0 || action.StackOffset % sizeof(ulong) != 0 ||
                        action.StackOffset / sizeof(ulong) > ArmUnwindEncoding.MaximumPairOffset)
                        throw Errors.Create(ErrorCode.Unwind);
                    int vector = action.Register - ArmUnwindEncoding.FirstVector;
                    data.Byte((byte)(ArmUnwindEncoding.SaveVectorPair | (vector >> ArmUnwindEncoding.RegisterHighShift)));
                    data.Byte((byte)(((vector & ArmUnwindEncoding.RegisterLowMask) << ArmUnwindEncoding.RegisterLowShift) |
                        (action.StackOffset / sizeof(ulong))));
                    return;
                case FrameActionKind.Allocate:
                case FrameActionKind.Release:
                    if (action.Bytes <= 0 || action.Bytes % ArmUnwindEncoding.UnitBytes != 0)
                        throw Errors.Create(ErrorCode.Unwind);
                    int units = action.Bytes / ArmUnwindEncoding.UnitBytes;
                    if (units < ArmUnwindEncoding.SmallUnits) data.Byte((byte)units);
                    else if (units < ArmUnwindEncoding.MediumUnits)
                    {
                        data.Byte((byte)(ArmUnwindEncoding.AllocateMedium | (units >> ArmUnwindEncoding.HighByteShift)));
                        data.Byte(unchecked((byte)units));
                    }
                    else if (units < ArmUnwindEncoding.LargeUnits)
                    {
                        data.Byte(ArmUnwindEncoding.AllocateLarge);
                        data.Byte((byte)(units >> ArmUnwindEncoding.HighWordShift));
                        data.Byte(unchecked((byte)(units >> ArmUnwindEncoding.HighByteShift)));
                        data.Byte(unchecked((byte)units));
                    }
                    else throw Errors.Create(ErrorCode.Unwind);
                    return;
                default: throw Errors.Create(ErrorCode.Unwind);
            }
        }

        internal sealed class Registration : IDisposable
        {
            private nint _table;
            private bool _registered;
            internal Registration(nint code, int codeBytes, int unwindOffset)
            {
                if (HostTarget.Current != new HostTarget(HostArchitecture.Arm64, HostSystem.Windows) ||
                    code == 0 || codeBytes <= 0 || unwindOffset < codeBytes ||
                    unwindOffset % UnwindEncoding.RecordAlignment != 0) throw Errors.Create(ErrorCode.Unwind);
                try
                {
                    _table = (nint)NativeMemory.AllocZeroed(ArmUnwindEncoding.PdataBytes);
                    if (_table == 0) throw new OutOfMemoryException();
                    ((uint*)_table)[0] = 0; ((uint*)_table)[1] = (uint)unwindOffset;
                    if (!RtlAddFunctionTable(_table, UnwindEncoding.SingleFunction, unchecked((ulong)(nuint)code)))
                        throw Errors.Create(ErrorCode.Unwind);
                    _registered = true;
                }
                catch { Dispose(); throw; }
            }
            public void Dispose()
            {
                if (_registered)
                {
                    if (!RtlDeleteFunctionTable(_table)) throw Errors.Create(ErrorCode.Unwind);
                    _registered = false;
                }
                NativeMemory.Free((void*)_table); _table = 0;
            }
            [DllImport(PlatformConstants.WindowsLibrary)]
            [return: MarshalAs(UnmanagedType.U1)]
            private static extern bool RtlAddFunctionTable(nint table, uint count, ulong imageBase);
            [DllImport(PlatformConstants.WindowsLibrary)]
            [return: MarshalAs(UnmanagedType.U1)]
            private static extern bool RtlDeleteFunctionTable(nint table);
        }
    }

}
