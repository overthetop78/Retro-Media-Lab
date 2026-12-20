using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Z80ArithmeticConstants = RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Constants.Z80ArithmeticConstants;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Enums;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Services.Compilation;

internal static unsafe class Z80CompilationFlags
{
    internal readonly record struct Access(Dynarec.TranslationLocation Location, ulong FirstSpace, int FirstService)
    {
        internal Dynarec.Value Read(Dynarec.RegionBuilder builder, Z80FlagsTable table, Dynarec.Value index)
            => Z80CompilationFlags.Read(builder, Location, FirstSpace, FirstService, table, index);
    }
    internal static byte[] Data(Z80FlagsTable table) => table switch
    {
        Z80FlagsTable.Sz => Z80FlagTables.SZ,
        Z80FlagsTable.Bit => Z80FlagTables.SZ_BIT,
        Z80FlagsTable.Parity => Z80FlagTables.SZP,
        Z80FlagsTable.Increment => Z80FlagTables.SZHV_inc,
        Z80FlagsTable.Decrement => Z80FlagTables.SZHV_dec,
        Z80FlagsTable.Add => Z80FlagTables.SZHVC_add,
        Z80FlagsTable.Subtract => Z80FlagTables.SZHVC_sub,
        _ => throw new ArgumentOutOfRangeException(nameof(table))
    };

    internal static ulong Space(ulong firstSpace, Z80FlagsTable table)
        => checked(firstSpace + (uint)table);
    internal static int AddressBits(Z80FlagsTable table)
        => table is Z80FlagsTable.Add or Z80FlagsTable.Subtract
            ? Z80ArithmeticConstants.LargeFlagsBits : Z80ArithmeticConstants.SmallFlagsBits;

    internal static Dynarec.MemorySpaceSpec[] CreateLayouts(ulong firstSpace)
    {
        var spaces = new Dynarec.MemorySpaceSpec[Z80ArithmeticConstants.FlagsTableCount];
        for (int index = 0; index < spaces.Length; index++)
        {
            var table = (Z80FlagsTable)index;
            int bits = AddressBits(table);
            spaces[index] = new(Space(firstSpace, table), bits, bits);
        }
        return spaces;
    }

    internal static void Map(Dynarec.GuestMemory memory, ulong firstSpace)
    {
        for (int index = 0; index < Z80ArithmeticConstants.FlagsTableCount; index++)
        {
            var table = (Z80FlagsTable)index;
            memory.MapRom(Space(firstSpace, table), 0, Data(table));
        }
    }

    internal static Dynarec.Value Read(Dynarec.RegionBuilder builder, Dynarec.TranslationLocation location,
        ulong firstSpace, int firstService, Z80FlagsTable table, Dynarec.Value index)
        => builder.Emit(Dynarec.IrOp.LoadMemory, Dynarec.DataType.I32,
            builder.Emit(Dynarec.IrOp.ZeroExtend, Dynarec.DataType.I64, index),
            immediate: (ulong)builder.AddExit(location, [], false),
            high: (ulong)builder.AddExit(location, [], true),
            auxiliary: builder.AddMemoryAccess(new(Space(firstSpace, table), sizeof(byte), sizeof(byte),
                false, false, checked(firstService + (int)table))));

    internal static Dynarec.ServiceDefinition Definition(int firstService, Z80FlagsTable table)
    {
        nint address = table switch
        {
            Z80FlagsTable.Sz => (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&Read0,
            Z80FlagsTable.Bit => (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&Read1,
            Z80FlagsTable.Parity => (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&Read2,
            Z80FlagsTable.Increment => (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&Read3,
            Z80FlagsTable.Decrement => (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&Read4,
            Z80FlagsTable.Add => (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&Read5,
            Z80FlagsTable.Subtract => (nint)(delegate* unmanaged[Cdecl]<Dynarec.NativeContext*, ulong, uint>)&Read6,
            _ => throw new ArgumentOutOfRangeException(nameof(table))
        };
        return new(checked(firstService + (int)table), address, Dynarec.DataType.I32,
            [Dynarec.DataType.I64], new(Dynarec.FieldSet.Empty, Dynarec.FieldSet.Empty,
                Dynarec.MemoryEffects.Read, Dynarec.TimingEffects.None, false, false), true);
    }

    private static uint Read(Dynarec.NativeContext* context, Z80FlagsTable table, ulong address)
    {
        try
        {
            byte[] data = Data(table);
            if (address >= (ulong)data.Length)
                throw new InvalidOperationException(Z80ArithmeticConstants.FlagsError);
            return data[checked((int)address)];
        }
        catch (Exception error) { Dynarec.ReportFault(context, error); return 0; }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint Read0(Dynarec.NativeContext* context, ulong address)
        => Read(context, Z80FlagsTable.Sz, address);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint Read1(Dynarec.NativeContext* context, ulong address)
        => Read(context, Z80FlagsTable.Bit, address);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint Read2(Dynarec.NativeContext* context, ulong address)
        => Read(context, Z80FlagsTable.Parity, address);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint Read3(Dynarec.NativeContext* context, ulong address)
        => Read(context, Z80FlagsTable.Increment, address);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint Read4(Dynarec.NativeContext* context, ulong address)
        => Read(context, Z80FlagsTable.Decrement, address);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint Read5(Dynarec.NativeContext* context, ulong address)
        => Read(context, Z80FlagsTable.Add, address);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static uint Read6(Dynarec.NativeContext* context, ulong address)
        => Read(context, Z80FlagsTable.Subtract, address);

}

