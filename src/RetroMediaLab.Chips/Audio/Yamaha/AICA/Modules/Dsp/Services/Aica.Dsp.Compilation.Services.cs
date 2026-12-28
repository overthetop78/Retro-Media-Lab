using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Dsp;

internal sealed unsafe partial class AicaDsp
{
    private sealed partial class PortableFrontend
    {
        private static PortableFrontend Owner(Dynarec.NativeContext* context)
        {
            if (context == null || context->ServiceOwner == 0 ||
                GCHandle.FromIntPtr(context->ServiceOwner).Target is not PortableFrontend owner)
                throw new InvalidOperationException();
            return owner;
        }
        private static Dynarec.ServiceSet CreateServices()
        {
            int firstTemporary = Marshal.OffsetOf<DspState>(nameof(DspState.TEMP)).ToInt32() / sizeof(int);
            var temporaries = new Dynarec.FieldSet(false, Enumerable.Range(firstTemporary, DspTemporaryEntries).ToArray());
            var readTemporary = new Dynarec.ServiceEffects(temporaries, Dynarec.FieldSet.Empty,
                Dynarec.MemoryEffects.Read, Dynarec.TimingEffects.None, false, false);
            var writeTemporary = new Dynarec.ServiceEffects(Dynarec.FieldSet.Empty, temporaries,
                Dynarec.MemoryEffects.Write, Dynarec.TimingEffects.None, false, false);
            var read = new Dynarec.ServiceEffects(Dynarec.FieldSet.Empty, Dynarec.FieldSet.Empty,
                Dynarec.MemoryEffects.Read, Dynarec.TimingEffects.None, false, false);
            var write = new Dynarec.ServiceEffects(Dynarec.FieldSet.Empty, Dynarec.FieldSet.Empty,
                Dynarec.MemoryEffects.Write, Dynarec.TimingEffects.None, false, false);
            return new([
                new(ReadService(PortableSpace.Temporary), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadTemporary,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], readTemporary, true),
                new(WriteService(PortableSpace.Temporary), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteTemporary,
                    null, [Dynarec.DataType.I64, Dynarec.DataType.I32], writeTemporary, true),
                new(ReadService(PortableSpace.Data), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadData,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                new(WriteService(PortableSpace.Data), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteData,
                    null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true),
                new(ReadService(PortableSpace.Ram), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadRam,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true),
                new(WriteService(PortableSpace.Ram), (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteRam,
                    null, [Dynarec.DataType.I64, Dynarec.DataType.I32], write, true),
                new(PortableSampleReadService, (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadSample,
                    Dynarec.DataType.I32, [Dynarec.DataType.I64], read, true)
            ]);
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadTemporary(Dynarec.NativeContext* context, ulong address)
        {
            try { return Owner(context).Read(PortableSpace.Temporary, address); }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void WriteTemporary(Dynarec.NativeContext* context, ulong address, uint value)
        {
            try { Owner(context).Write(PortableSpace.Temporary, address, value); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadData(Dynarec.NativeContext* context, ulong address)
        {
            try { return Owner(context).Read(PortableSpace.Data, address); }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void WriteData(Dynarec.NativeContext* context, ulong address, uint value)
        {
            try { Owner(context).Write(PortableSpace.Data, address, value); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadSample(Dynarec.NativeContext* context, ulong address)
        {
            try { return Owner(context).Read(PortableSpace.SampleUnpack, address); }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint ReadRam(Dynarec.NativeContext* context, ulong address)
        {
            try { return Owner(context).Read(PortableSpace.Ram, address); }
            catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
        }
        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void WriteRam(Dynarec.NativeContext* context, ulong address, uint value)
        {
            try { Owner(context).Write(PortableSpace.Ram, address, value); }
            catch (Exception error) { Dynarec.ReportFault(context, error); }
        }

    }
    private static int ReadService(PortableSpace space) => ((int)space - 1) * PortableServiceStride;
    private static int WriteService(PortableSpace space) => ReadService(space) + 1;

}
