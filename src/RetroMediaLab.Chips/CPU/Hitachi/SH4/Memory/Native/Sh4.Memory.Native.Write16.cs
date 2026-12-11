using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4AddressSpace
{
    private static readonly nuint[] NativeWriteEntries16 = RuntimeInformation.ProcessArchitecture == Architecture.X86
        ? new nuint[]
        {
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler0X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler1X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler2X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler3X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler4X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler5X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler6X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler7X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler8X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler9X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler10X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler11X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler12X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler13X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler14X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler15X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler16X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler17X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler18X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler19X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler20X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler21X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler22X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler23X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler24X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler25X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler26X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler27X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler28X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler29X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler30X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, ushort, void>)&Write16Handler31X86
        }
        : new nuint[]
        {
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler0,
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler1,
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler2,
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler3,
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler4,
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler5,
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler6,
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler7,
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler8,
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler9,
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler10,
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler11,
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler12,
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler13,
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler14,
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler15,
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler16,
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler17,
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler18,
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler19,
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler20,
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler21,
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler22,
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler23,
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler24,
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler25,
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler26,
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler27,
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler28,
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler29,
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler30,
            (nuint)(delegate* unmanaged<uint, ushort, void>)&Write16Handler31
        };

    [UnmanagedCallersOnly]
    private static void Write16Handler0(uint address, ushort data) => WriteHandlers16[0]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler0X86(uint address, ushort data) => WriteHandlers16[0]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write16Handler1(uint address, ushort data) => WriteHandlers16[1]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler1X86(uint address, ushort data) => WriteHandlers16[1]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write16Handler2(uint address, ushort data) => WriteHandlers16[2]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler2X86(uint address, ushort data) => WriteHandlers16[2]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write16Handler3(uint address, ushort data) => WriteHandlers16[3]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler3X86(uint address, ushort data) => WriteHandlers16[3]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write16Handler4(uint address, ushort data) => WriteHandlers16[4]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler4X86(uint address, ushort data) => WriteHandlers16[4]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write16Handler5(uint address, ushort data) => WriteHandlers16[5]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler5X86(uint address, ushort data) => WriteHandlers16[5]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write16Handler6(uint address, ushort data) => WriteHandlers16[6]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler6X86(uint address, ushort data) => WriteHandlers16[6]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write16Handler7(uint address, ushort data) => WriteHandlers16[7]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler7X86(uint address, ushort data) => WriteHandlers16[7]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write16Handler8(uint address, ushort data) => WriteHandlers16[8]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler8X86(uint address, ushort data) => WriteHandlers16[8]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write16Handler9(uint address, ushort data) => WriteHandlers16[9]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler9X86(uint address, ushort data) => WriteHandlers16[9]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write16Handler10(uint address, ushort data) => WriteHandlers16[10]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler10X86(uint address, ushort data) => WriteHandlers16[10]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write16Handler11(uint address, ushort data) => WriteHandlers16[11]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler11X86(uint address, ushort data) => WriteHandlers16[11]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write16Handler12(uint address, ushort data) => WriteHandlers16[12]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler12X86(uint address, ushort data) => WriteHandlers16[12]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write16Handler13(uint address, ushort data) => WriteHandlers16[13]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler13X86(uint address, ushort data) => WriteHandlers16[13]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write16Handler14(uint address, ushort data) => WriteHandlers16[14]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler14X86(uint address, ushort data) => WriteHandlers16[14]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write16Handler15(uint address, ushort data) => WriteHandlers16[15]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler15X86(uint address, ushort data) => WriteHandlers16[15]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write16Handler16(uint address, ushort data) => WriteHandlers16[16]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler16X86(uint address, ushort data) => WriteHandlers16[16]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write16Handler17(uint address, ushort data) => WriteHandlers16[17]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler17X86(uint address, ushort data) => WriteHandlers16[17]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write16Handler18(uint address, ushort data) => WriteHandlers16[18]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler18X86(uint address, ushort data) => WriteHandlers16[18]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write16Handler19(uint address, ushort data) => WriteHandlers16[19]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler19X86(uint address, ushort data) => WriteHandlers16[19]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write16Handler20(uint address, ushort data) => WriteHandlers16[20]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler20X86(uint address, ushort data) => WriteHandlers16[20]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write16Handler21(uint address, ushort data) => WriteHandlers16[21]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler21X86(uint address, ushort data) => WriteHandlers16[21]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write16Handler22(uint address, ushort data) => WriteHandlers16[22]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler22X86(uint address, ushort data) => WriteHandlers16[22]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write16Handler23(uint address, ushort data) => WriteHandlers16[23]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler23X86(uint address, ushort data) => WriteHandlers16[23]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write16Handler24(uint address, ushort data) => WriteHandlers16[24]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler24X86(uint address, ushort data) => WriteHandlers16[24]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write16Handler25(uint address, ushort data) => WriteHandlers16[25]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler25X86(uint address, ushort data) => WriteHandlers16[25]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write16Handler26(uint address, ushort data) => WriteHandlers16[26]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler26X86(uint address, ushort data) => WriteHandlers16[26]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write16Handler27(uint address, ushort data) => WriteHandlers16[27]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler27X86(uint address, ushort data) => WriteHandlers16[27]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write16Handler28(uint address, ushort data) => WriteHandlers16[28]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler28X86(uint address, ushort data) => WriteHandlers16[28]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write16Handler29(uint address, ushort data) => WriteHandlers16[29]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler29X86(uint address, ushort data) => WriteHandlers16[29]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write16Handler30(uint address, ushort data) => WriteHandlers16[30]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler30X86(uint address, ushort data) => WriteHandlers16[30]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write16Handler31(uint address, ushort data) => WriteHandlers16[31]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write16Handler31X86(uint address, ushort data) => WriteHandlers16[31]!(address, data);

}
