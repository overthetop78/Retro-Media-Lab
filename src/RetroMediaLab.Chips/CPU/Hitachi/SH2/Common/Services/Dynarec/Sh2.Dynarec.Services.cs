using Contracts = RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Common;
internal unsafe interface ISh2NativeServices
{
    uint Read8(Dynarec.NativeContext* context, uint address);
    uint Read16(Dynarec.NativeContext* context, uint address);
    uint Read32(Dynarec.NativeContext* context, uint address);
    void Write8(Dynarec.NativeContext* context, uint address, uint value);
    void Write16(Dynarec.NativeContext* context, uint address, uint value);
    void Write32(Dynarec.NativeContext* context, uint address, uint value);
    void Charge(Dynarec.NativeContext* context, uint cycles);
    void Illegal(Dynarec.NativeContext* context);
    void IllegalSlot(Dynarec.NativeContext* context);
    void Sleep(Dynarec.NativeContext* context);
    ulong DtIdleWindow(Dynarec.NativeContext* context, uint index);
    void RefreshReadPage(Dynarec.NativeContext* context, uint page);
    uint ReadRegister(Dynarec.NativeContext* context, ulong address);
    void WriteRegister(Dynarec.NativeContext* context, ulong address, uint value);
}
internal static unsafe class Sh2NativeServices
{
    private static ISh2NativeServices Owner(Dynarec.NativeContext* context)
    {
        if (context == null || context->ServiceOwner == 0 ||
            GCHandle.FromIntPtr(context->ServiceOwner).Target is not ISh2NativeServices owner)
            throw new InvalidOperationException(Sh2CompilationConstants.StateError);
        return owner;
    }
    internal static Dynarec.ServiceSet Create()
    {
        var hardware = new Dynarec.ServiceEffects(Dynarec.FieldSet.Every, Dynarec.FieldSet.Every,
            Dynarec.MemoryEffects.Read | Dynarec.MemoryEffects.Write | Dynarec.MemoryEffects.Observable,
            Dynarec.TimingEffects.None, false, false);
        return new([
            new((int)Sh2CompilationConstants.Helper.Read8,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&Read8,
                Dynarec.DataType.I32, [Dynarec.DataType.I32], hardware, true),
            new((int)Sh2CompilationConstants.Helper.Read16,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&Read16,
                Dynarec.DataType.I32, [Dynarec.DataType.I32], hardware, true),
            new((int)Sh2CompilationConstants.Helper.Read32,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint>)&Read32,
                Dynarec.DataType.I32, [Dynarec.DataType.I32], hardware, true),
            new((int)Sh2CompilationConstants.Helper.Write8,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&Write8,
                null, [Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
            new((int)Sh2CompilationConstants.Helper.Write16,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&Write16,
                null, [Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
            new((int)Sh2CompilationConstants.Helper.Write32,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, uint, void>)&Write32,
                null, [Dynarec.DataType.I32, Dynarec.DataType.I32], hardware, true),
            new((int)Sh2CompilationConstants.Helper.Charge,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&Charge,
                null, [Dynarec.DataType.I32], hardware, true),
            new((int)Sh2CompilationConstants.Helper.Illegal,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&Illegal,
                null, [], hardware, true),
            new((int)Sh2CompilationConstants.Helper.IllegalSlot,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&IllegalSlot,
                null, [], hardware, true),
            new((int)Sh2CompilationConstants.Helper.Sleep,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, void>)&Sleep,
                null, [], hardware, true),
            new((int)Sh2CompilationConstants.Helper.DtIdleWindow,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, ulong>)&DtIdleWindow,
                Dynarec.DataType.I64, [Dynarec.DataType.I32], hardware, true),
            new((int)Sh2CompilationConstants.Helper.RefreshReadPage,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, uint, void>)&RefreshReadPage,
                null, [Dynarec.DataType.I32], hardware, true),
            new((int)Sh2CompilationConstants.Helper.ReadRegister,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadRegister,
                Dynarec.DataType.I32, [Dynarec.DataType.I64], hardware, true),
            new((int)Sh2CompilationConstants.Helper.WriteRegister,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteRegister,
                null, [Dynarec.DataType.I64, Dynarec.DataType.I32], hardware, true),
            new((int)Sh2CompilationConstants.Helper.ReadMemoryFault32,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&ReadMemoryFault32,
                Dynarec.DataType.I32, [Dynarec.DataType.I64], hardware, true),
            new((int)Sh2CompilationConstants.Helper.ReadMemoryFault64,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, ulong>)&ReadMemoryFault64,
                Dynarec.DataType.I64, [Dynarec.DataType.I64], hardware, true),
            new((int)Sh2CompilationConstants.Helper.WriteMemoryFault32,
                (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint, void>)&WriteMemoryFault32,
                null, [Dynarec.DataType.I64, Dynarec.DataType.I32], hardware, true),
        ]);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint Read8(Dynarec.NativeContext* context, uint address)
    {
        try { return Owner(context).Read8(context, address); }
        catch (Exception error)
        {
            Dynarec.ReportFault(context, error);
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint Read16(Dynarec.NativeContext* context, uint address)
    {
        try { return Owner(context).Read16(context, address); }
        catch (Exception error)
        {
            Dynarec.ReportFault(context, error);
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint Read32(Dynarec.NativeContext* context, uint address)
    {
        try { return Owner(context).Read32(context, address); }
        catch (Exception error)
        {
            Dynarec.ReportFault(context, error);
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Write8(Dynarec.NativeContext* context, uint address, uint value)
    {
        try { Owner(context).Write8(context, address, value); }
        catch (Exception error)
        {
            Dynarec.ReportFault(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Write16(Dynarec.NativeContext* context, uint address, uint value)
    {
        try { Owner(context).Write16(context, address, value); }
        catch (Exception error)
        {
            Dynarec.ReportFault(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Write32(Dynarec.NativeContext* context, uint address, uint value)
    {
        try { Owner(context).Write32(context, address, value); }
        catch (Exception error)
        {
            Dynarec.ReportFault(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Charge(Dynarec.NativeContext* context, uint cycles)
    {
        try { Owner(context).Charge(context, cycles); }
        catch (Exception error)
        {
            Dynarec.ReportFault(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Illegal(Dynarec.NativeContext* context)
    {
        try { Owner(context).Illegal(context); }
        catch (Exception error)
        {
            Dynarec.ReportFault(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void IllegalSlot(Dynarec.NativeContext* context)
    {
        try { Owner(context).IllegalSlot(context); }
        catch (Exception error)
        {
            Dynarec.ReportFault(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Sleep(Dynarec.NativeContext* context)
    {
        try { Owner(context).Sleep(context); }
        catch (Exception error)
        {
            Dynarec.ReportFault(context, error);

        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static ulong DtIdleWindow(Dynarec.NativeContext* context, uint index)
    {
        try { return Owner(context).DtIdleWindow(context, index); }
        catch (Exception error)
        {
            Dynarec.ReportFault(context, error);
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void RefreshReadPage(Dynarec.NativeContext* context, uint page)
    {
        try { Owner(context).RefreshReadPage(context, page); }
        catch (Exception error)
        {
            Dynarec.ReportFault(context, error);

        }
    }
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint ReadRegister(Dynarec.NativeContext* context, ulong address)
    {
        try { return Owner(context).ReadRegister(context, address); }
        catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
    }
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void WriteRegister(Dynarec.NativeContext* context, ulong address, uint value)
    {
        try { Owner(context).WriteRegister(context, address, value); }
        catch (Exception error) { Dynarec.ReportFault(context, error); }
    }
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint ReadMemoryFault32(Dynarec.NativeContext* context, ulong address)
    {
        Dynarec.ReportFault(context, new InvalidOperationException(Sh2CompilationConstants.MemoryError));
        return 0;
    }
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static ulong ReadMemoryFault64(Dynarec.NativeContext* context, ulong address)
    {
        Dynarec.ReportFault(context, new InvalidOperationException(Sh2CompilationConstants.MemoryError));
        return 0;
    }
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void WriteMemoryFault32(Dynarec.NativeContext* context, ulong address, uint value)
        => Dynarec.ReportFault(context, new InvalidOperationException(Sh2CompilationConstants.MemoryError));
}
internal partial class Sh2<TBus> where TBus : ISh2Bus
{
    private sealed unsafe partial class PortableFrontend
    {

        private static int RegisterIndex(ulong address)
        {
            if (address >= Sh2CompilationConstants.RegisterBytes || (address & (sizeof(uint) - 1)) != 0)
                throw new InvalidOperationException(Sh2CompilationConstants.MemoryError);
            return checked((int)(address / sizeof(uint)));
        }
        uint ISh2NativeServices.ReadRegister(Dynarec.NativeContext* context, ulong address) => _cpu.R[RegisterIndex(address)];
        void ISh2NativeServices.WriteRegister(Dynarec.NativeContext* context, ulong address, uint value) => _cpu.R[RegisterIndex(address)] = value;
        private ulong ReadDtIdleWindow(uint index)
        {
            if (index >= Sh2CompilationConstants.RegisterCount) throw new InvalidOperationException(Sh2CompilationConstants.StateError);
            if (!_cpu.AccelerateIdleLoops || _cpu.ObserveInstructions || _cpu.R[index] <= 1) return 0;
            if (_cpu._bus.Fetch16(unchecked(_cpu.PC - sizeof(ushort))) != Sh2CompilationConstants.DtLoopOpcode) return 0;
            int clocks = unchecked(3 + _cpu._bus.WaitStates(unchecked(_cpu.PC - Sh2CompilationConstants.PcAdvance), false)
                + _cpu._bus.WaitStates(unchecked(_cpu.PC - sizeof(ushort)), false));
            uint loops = _cpu.IdleIterations(unchecked(_cpu.R[index] - 1), clocks);
            return loops | ((ulong)(uint)clocks << 32);
        }
        private void EnterSleep()
        {
            _cpu.Sleeping = true;
            if (_cpu._bus is ISh2PowerControlBus power)
            {
                _cpu.step(2);
                _cpu.SynchronizeBusClock();
                power.EnterSleepInstruction();
                _cpu.YieldExecution();
            }
        }

        uint ISh2NativeServices.Read8(Dynarec.NativeContext* context, uint address)
        {
            try { return _cpu.readByte(address); }
            finally { _cpu.GetPortableKey(); }
        }

        uint ISh2NativeServices.Read16(Dynarec.NativeContext* context, uint address)
        {
            try { return _cpu.readWord(address); }
            finally { _cpu.GetPortableKey(); }
        }

        uint ISh2NativeServices.Read32(Dynarec.NativeContext* context, uint address)
        {
            try { return _cpu.readLong(address); }
            finally { _cpu.GetPortableKey(); }
        }

        void ISh2NativeServices.Write8(Dynarec.NativeContext* context, uint address, uint value)
        {
            try { _cpu.writeByte(address, value); }
            finally { _cpu.GetPortableKey(); }
        }

        void ISh2NativeServices.Write16(Dynarec.NativeContext* context, uint address, uint value)
        {
            try { _cpu.writeWord(address, value); }
            finally { _cpu.GetPortableKey(); }
        }

        void ISh2NativeServices.Write32(Dynarec.NativeContext* context, uint address, uint value)
        {
            try { _cpu.writeLong(address, value); }
            finally { _cpu.GetPortableKey(); }
        }

        void ISh2NativeServices.Charge(Dynarec.NativeContext* context, uint cycles)
        {
            try { _cpu.step(unchecked((int)cycles)); }
            finally { _cpu.GetPortableKey(); }
        }

        void ISh2NativeServices.Illegal(Dynarec.NativeContext* context)
        {
            try { _cpu.illegalInstruction(); }
            finally { _cpu.GetPortableKey(); }
        }

        void ISh2NativeServices.IllegalSlot(Dynarec.NativeContext* context)
        {
            try { _cpu.illegalSlotInstruction(); }
            finally { _cpu.GetPortableKey(); }
        }

        void ISh2NativeServices.Sleep(Dynarec.NativeContext* context)
        {
            try { EnterSleep(); }
            finally { _cpu.GetPortableKey(); }
        }

        ulong ISh2NativeServices.DtIdleWindow(Dynarec.NativeContext* context, uint index)
        {
            try { return ReadDtIdleWindow(index); }
            finally { _cpu.GetPortableKey(); }
        }

        void ISh2NativeServices.RefreshReadPage(Dynarec.NativeContext* context, uint page)
        {
            try { RequestReadPageRefresh(page); }
            finally { _cpu.GetPortableKey(); }
        }
    }
}
