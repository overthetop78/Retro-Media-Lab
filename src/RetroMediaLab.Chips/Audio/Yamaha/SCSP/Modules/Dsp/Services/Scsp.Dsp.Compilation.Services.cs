using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        private sealed unsafe partial class PortableFrontend
        {
            private static Dynarec.ServiceSet CreateServices()
            {
                var read = new Dynarec.ServiceEffects(Dynarec.FieldSet.Empty, Dynarec.FieldSet.Empty, Dynarec.MemoryEffects.Read, Dynarec.TimingEffects.None, false, false);
                var write = new Dynarec.ServiceEffects(Dynarec.FieldSet.Empty, Dynarec.FieldSet.Empty, Dynarec.MemoryEffects.Write, Dynarec.TimingEffects.None, false, false);
                return new([
                    new(ReadService(PortableSpace.Temp), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadTemp, Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                    new(WriteService(PortableSpace.Temp), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteTemp, null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true),
                    new(ReadService(PortableSpace.Mems), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadMems, Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                    new(WriteService(PortableSpace.Mems), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteMems, null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true),
                    new(ReadService(PortableSpace.Mixs), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadMixs, Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                    new(WriteService(PortableSpace.Mixs), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteMixs, null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true),
                    new(ReadService(PortableSpace.Exts), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadExts, Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                    new(WriteService(PortableSpace.Exts), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteExts, null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true),
                    new(ReadService(PortableSpace.Coef), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadCoef, Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                    new(WriteService(PortableSpace.Coef), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteCoef, null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true),
                    new(ReadService(PortableSpace.Madrs), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadMadrs, Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                    new(WriteService(PortableSpace.Madrs), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteMadrs, null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true),
                    new(ReadService(PortableSpace.Effects), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadEffects, Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                    new(WriteService(PortableSpace.Effects), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteEffects, null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true),
                    new(ReadService(PortableSpace.Ram), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadRam, Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                    new(WriteService(PortableSpace.Ram), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteRam, null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true),
                ]);
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static uint ReadTemp(Dynarec.NativeContext* context, ulong address)
            {
                try { return ServiceContext.Resolve(context).Read(PortableSpace.Temp, address); }
                catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static void WriteTemp(Dynarec.NativeContext* context, ulong address, uint value)
            {
                try { ServiceContext.Resolve(context).Write(PortableSpace.Temp, address, value); }
                catch (Exception error) { Dynarec.ReportFault(context, error); }
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static uint ReadMems(Dynarec.NativeContext* context, ulong address)
            {
                try { return ServiceContext.Resolve(context).Read(PortableSpace.Mems, address); }
                catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static void WriteMems(Dynarec.NativeContext* context, ulong address, uint value)
            {
                try { ServiceContext.Resolve(context).Write(PortableSpace.Mems, address, value); }
                catch (Exception error) { Dynarec.ReportFault(context, error); }
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static uint ReadMixs(Dynarec.NativeContext* context, ulong address)
            {
                try { return ServiceContext.Resolve(context).Read(PortableSpace.Mixs, address); }
                catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static void WriteMixs(Dynarec.NativeContext* context, ulong address, uint value)
            {
                try { ServiceContext.Resolve(context).Write(PortableSpace.Mixs, address, value); }
                catch (Exception error) { Dynarec.ReportFault(context, error); }
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static uint ReadExts(Dynarec.NativeContext* context, ulong address)
            {
                try { return ServiceContext.Resolve(context).Read(PortableSpace.Exts, address); }
                catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static void WriteExts(Dynarec.NativeContext* context, ulong address, uint value)
            {
                try { ServiceContext.Resolve(context).Write(PortableSpace.Exts, address, value); }
                catch (Exception error) { Dynarec.ReportFault(context, error); }
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static uint ReadCoef(Dynarec.NativeContext* context, ulong address)
            {
                try { return ServiceContext.Resolve(context).Read(PortableSpace.Coef, address); }
                catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static void WriteCoef(Dynarec.NativeContext* context, ulong address, uint value)
            {
                try { ServiceContext.Resolve(context).Write(PortableSpace.Coef, address, value); }
                catch (Exception error) { Dynarec.ReportFault(context, error); }
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static uint ReadMadrs(Dynarec.NativeContext* context, ulong address)
            {
                try { return ServiceContext.Resolve(context).Read(PortableSpace.Madrs, address); }
                catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static void WriteMadrs(Dynarec.NativeContext* context, ulong address, uint value)
            {
                try { ServiceContext.Resolve(context).Write(PortableSpace.Madrs, address, value); }
                catch (Exception error) { Dynarec.ReportFault(context, error); }
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static uint ReadEffects(Dynarec.NativeContext* context, ulong address)
            {
                try { return ServiceContext.Resolve(context).Read(PortableSpace.Effects, address); }
                catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static void WriteEffects(Dynarec.NativeContext* context, ulong address, uint value)
            {
                try { ServiceContext.Resolve(context).Write(PortableSpace.Effects, address, value); }
                catch (Exception error) { Dynarec.ReportFault(context, error); }
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static uint ReadRam(Dynarec.NativeContext* context, ulong address)
            {
                try { return ServiceContext.Resolve(context).Read(PortableSpace.Ram, address); }
                catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
            }
            [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
            private static void WriteRam(Dynarec.NativeContext* context, ulong address, uint value)
            {
                try { ServiceContext.Resolve(context).Write(PortableSpace.Ram, address, value); }
                catch (Exception error) { Dynarec.ReportFault(context, error); }
            }
            // Shared native images retain service code, never a particular chip instance.
            private sealed class ServiceContext : SafeHandle
            {
                internal ServiceContext(PortableFrontend owner) : base(0, true)
                {
                    ArgumentNullException.ThrowIfNull(owner);
                    SetHandle(GCHandle.ToIntPtr(GCHandle.Alloc(owner, GCHandleType.Weak)));
                }
                public override bool IsInvalid => handle == 0;
                internal static PortableFrontend Resolve(Dynarec.NativeContext* context)
                {
                    if (context == null || context->ServiceOwner == 0 ||
                        GCHandle.FromIntPtr(context->ServiceOwner).Target is not PortableFrontend owner)
                        throw new InvalidOperationException();
                    return owner;
                }
                protected override bool ReleaseHandle()
                {
                    GCHandle.FromIntPtr(handle).Free();
                    handle = 0;
                    return true;
                }
            }
        }
    }
}
