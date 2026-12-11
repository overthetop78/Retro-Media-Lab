using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4AddressSpace
{
    private static readonly nuint[] NativeWriteEntries8 = RuntimeInformation.ProcessArchitecture == Architecture.X86
        ? new nuint[]
        {
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler0X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler1X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler2X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler3X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler4X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler5X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler6X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler7X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler8X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler9X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler10X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler11X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler12X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler13X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler14X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler15X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler16X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler17X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler18X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler19X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler20X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler21X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler22X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler23X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler24X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler25X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler26X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler27X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler28X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler29X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler30X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte, void>)&Write8Handler31X86
        }
        : new nuint[]
        {
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler0,
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler1,
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler2,
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler3,
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler4,
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler5,
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler6,
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler7,
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler8,
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler9,
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler10,
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler11,
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler12,
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler13,
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler14,
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler15,
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler16,
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler17,
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler18,
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler19,
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler20,
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler21,
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler22,
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler23,
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler24,
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler25,
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler26,
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler27,
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler28,
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler29,
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler30,
            (nuint)(delegate* unmanaged<uint, byte, void>)&Write8Handler31
        };

    [UnmanagedCallersOnly]
    private static void Write8Handler0(uint address, byte data) => WriteHandlers8[0]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler0X86(uint address, byte data) => WriteHandlers8[0]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write8Handler1(uint address, byte data) => WriteHandlers8[1]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler1X86(uint address, byte data) => WriteHandlers8[1]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write8Handler2(uint address, byte data) => WriteHandlers8[2]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler2X86(uint address, byte data) => WriteHandlers8[2]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write8Handler3(uint address, byte data) => WriteHandlers8[3]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler3X86(uint address, byte data) => WriteHandlers8[3]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write8Handler4(uint address, byte data) => WriteHandlers8[4]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler4X86(uint address, byte data) => WriteHandlers8[4]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write8Handler5(uint address, byte data) => WriteHandlers8[5]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler5X86(uint address, byte data) => WriteHandlers8[5]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write8Handler6(uint address, byte data) => WriteHandlers8[6]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler6X86(uint address, byte data) => WriteHandlers8[6]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write8Handler7(uint address, byte data) => WriteHandlers8[7]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler7X86(uint address, byte data) => WriteHandlers8[7]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write8Handler8(uint address, byte data) => WriteHandlers8[8]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler8X86(uint address, byte data) => WriteHandlers8[8]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write8Handler9(uint address, byte data) => WriteHandlers8[9]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler9X86(uint address, byte data) => WriteHandlers8[9]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write8Handler10(uint address, byte data) => WriteHandlers8[10]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler10X86(uint address, byte data) => WriteHandlers8[10]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write8Handler11(uint address, byte data) => WriteHandlers8[11]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler11X86(uint address, byte data) => WriteHandlers8[11]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write8Handler12(uint address, byte data) => WriteHandlers8[12]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler12X86(uint address, byte data) => WriteHandlers8[12]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write8Handler13(uint address, byte data) => WriteHandlers8[13]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler13X86(uint address, byte data) => WriteHandlers8[13]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write8Handler14(uint address, byte data) => WriteHandlers8[14]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler14X86(uint address, byte data) => WriteHandlers8[14]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write8Handler15(uint address, byte data) => WriteHandlers8[15]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler15X86(uint address, byte data) => WriteHandlers8[15]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write8Handler16(uint address, byte data) => WriteHandlers8[16]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler16X86(uint address, byte data) => WriteHandlers8[16]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write8Handler17(uint address, byte data) => WriteHandlers8[17]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler17X86(uint address, byte data) => WriteHandlers8[17]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write8Handler18(uint address, byte data) => WriteHandlers8[18]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler18X86(uint address, byte data) => WriteHandlers8[18]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write8Handler19(uint address, byte data) => WriteHandlers8[19]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler19X86(uint address, byte data) => WriteHandlers8[19]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write8Handler20(uint address, byte data) => WriteHandlers8[20]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler20X86(uint address, byte data) => WriteHandlers8[20]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write8Handler21(uint address, byte data) => WriteHandlers8[21]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler21X86(uint address, byte data) => WriteHandlers8[21]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write8Handler22(uint address, byte data) => WriteHandlers8[22]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler22X86(uint address, byte data) => WriteHandlers8[22]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write8Handler23(uint address, byte data) => WriteHandlers8[23]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler23X86(uint address, byte data) => WriteHandlers8[23]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write8Handler24(uint address, byte data) => WriteHandlers8[24]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler24X86(uint address, byte data) => WriteHandlers8[24]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write8Handler25(uint address, byte data) => WriteHandlers8[25]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler25X86(uint address, byte data) => WriteHandlers8[25]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write8Handler26(uint address, byte data) => WriteHandlers8[26]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler26X86(uint address, byte data) => WriteHandlers8[26]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write8Handler27(uint address, byte data) => WriteHandlers8[27]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler27X86(uint address, byte data) => WriteHandlers8[27]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write8Handler28(uint address, byte data) => WriteHandlers8[28]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler28X86(uint address, byte data) => WriteHandlers8[28]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write8Handler29(uint address, byte data) => WriteHandlers8[29]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler29X86(uint address, byte data) => WriteHandlers8[29]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write8Handler30(uint address, byte data) => WriteHandlers8[30]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler30X86(uint address, byte data) => WriteHandlers8[30]!(address, data);

    [UnmanagedCallersOnly]
    private static void Write8Handler31(uint address, byte data) => WriteHandlers8[31]!(address, data);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static void Write8Handler31X86(uint address, byte data) => WriteHandlers8[31]!(address, data);

}
