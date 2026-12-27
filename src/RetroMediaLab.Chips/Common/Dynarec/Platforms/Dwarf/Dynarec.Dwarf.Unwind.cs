using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{
    private static class DwarfUnwind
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
            foreach (byte value in UnwindTables.CieAugmentation) buffer.Byte(value);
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
                HostArchitecture.X64 when register < IntelEncoding.RegisterLimit64 => UnwindTables.X64DwarfRegisters[register],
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
}
