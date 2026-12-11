using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4AddressSpace
{
    private static readonly nuint[] NativeReadEntries8 = RuntimeInformation.ProcessArchitecture == Architecture.X86
        ? new nuint[]
        {
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler0X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler1X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler2X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler3X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler4X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler5X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler6X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler7X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler8X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler9X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler10X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler11X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler12X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler13X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler14X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler15X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler16X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler17X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler18X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler19X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler20X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler21X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler22X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler23X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler24X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler25X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler26X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler27X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler28X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler29X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler30X86,
            (nuint)(delegate* unmanaged[Fastcall]<uint, byte>)&Read8Handler31X86
        }
        : new nuint[]
        {
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler0,
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler1,
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler2,
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler3,
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler4,
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler5,
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler6,
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler7,
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler8,
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler9,
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler10,
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler11,
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler12,
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler13,
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler14,
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler15,
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler16,
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler17,
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler18,
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler19,
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler20,
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler21,
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler22,
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler23,
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler24,
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler25,
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler26,
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler27,
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler28,
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler29,
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler30,
            (nuint)(delegate* unmanaged<uint, byte>)&Read8Handler31
        };

    [UnmanagedCallersOnly]
    private static byte Read8Handler0(uint address) => ReadHandlers8[0]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler0X86(uint address) => ReadHandlers8[0]!(address);

    [UnmanagedCallersOnly]
    private static byte Read8Handler1(uint address) => ReadHandlers8[1]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler1X86(uint address) => ReadHandlers8[1]!(address);

    [UnmanagedCallersOnly]
    private static byte Read8Handler2(uint address) => ReadHandlers8[2]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler2X86(uint address) => ReadHandlers8[2]!(address);

    [UnmanagedCallersOnly]
    private static byte Read8Handler3(uint address) => ReadHandlers8[3]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler3X86(uint address) => ReadHandlers8[3]!(address);

    [UnmanagedCallersOnly]
    private static byte Read8Handler4(uint address) => ReadHandlers8[4]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler4X86(uint address) => ReadHandlers8[4]!(address);

    [UnmanagedCallersOnly]
    private static byte Read8Handler5(uint address) => ReadHandlers8[5]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler5X86(uint address) => ReadHandlers8[5]!(address);

    [UnmanagedCallersOnly]
    private static byte Read8Handler6(uint address) => ReadHandlers8[6]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler6X86(uint address) => ReadHandlers8[6]!(address);

    [UnmanagedCallersOnly]
    private static byte Read8Handler7(uint address) => ReadHandlers8[7]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler7X86(uint address) => ReadHandlers8[7]!(address);

    [UnmanagedCallersOnly]
    private static byte Read8Handler8(uint address) => ReadHandlers8[8]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler8X86(uint address) => ReadHandlers8[8]!(address);

    [UnmanagedCallersOnly]
    private static byte Read8Handler9(uint address) => ReadHandlers8[9]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler9X86(uint address) => ReadHandlers8[9]!(address);

    [UnmanagedCallersOnly]
    private static byte Read8Handler10(uint address) => ReadHandlers8[10]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler10X86(uint address) => ReadHandlers8[10]!(address);

    [UnmanagedCallersOnly]
    private static byte Read8Handler11(uint address) => ReadHandlers8[11]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler11X86(uint address) => ReadHandlers8[11]!(address);

    [UnmanagedCallersOnly]
    private static byte Read8Handler12(uint address) => ReadHandlers8[12]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler12X86(uint address) => ReadHandlers8[12]!(address);

    [UnmanagedCallersOnly]
    private static byte Read8Handler13(uint address) => ReadHandlers8[13]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler13X86(uint address) => ReadHandlers8[13]!(address);

    [UnmanagedCallersOnly]
    private static byte Read8Handler14(uint address) => ReadHandlers8[14]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler14X86(uint address) => ReadHandlers8[14]!(address);

    [UnmanagedCallersOnly]
    private static byte Read8Handler15(uint address) => ReadHandlers8[15]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler15X86(uint address) => ReadHandlers8[15]!(address);

    [UnmanagedCallersOnly]
    private static byte Read8Handler16(uint address) => ReadHandlers8[16]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler16X86(uint address) => ReadHandlers8[16]!(address);

    [UnmanagedCallersOnly]
    private static byte Read8Handler17(uint address) => ReadHandlers8[17]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler17X86(uint address) => ReadHandlers8[17]!(address);

    [UnmanagedCallersOnly]
    private static byte Read8Handler18(uint address) => ReadHandlers8[18]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler18X86(uint address) => ReadHandlers8[18]!(address);

    [UnmanagedCallersOnly]
    private static byte Read8Handler19(uint address) => ReadHandlers8[19]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler19X86(uint address) => ReadHandlers8[19]!(address);

    [UnmanagedCallersOnly]
    private static byte Read8Handler20(uint address) => ReadHandlers8[20]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler20X86(uint address) => ReadHandlers8[20]!(address);

    [UnmanagedCallersOnly]
    private static byte Read8Handler21(uint address) => ReadHandlers8[21]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler21X86(uint address) => ReadHandlers8[21]!(address);

    [UnmanagedCallersOnly]
    private static byte Read8Handler22(uint address) => ReadHandlers8[22]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler22X86(uint address) => ReadHandlers8[22]!(address);

    [UnmanagedCallersOnly]
    private static byte Read8Handler23(uint address) => ReadHandlers8[23]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler23X86(uint address) => ReadHandlers8[23]!(address);

    [UnmanagedCallersOnly]
    private static byte Read8Handler24(uint address) => ReadHandlers8[24]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler24X86(uint address) => ReadHandlers8[24]!(address);

    [UnmanagedCallersOnly]
    private static byte Read8Handler25(uint address) => ReadHandlers8[25]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler25X86(uint address) => ReadHandlers8[25]!(address);

    [UnmanagedCallersOnly]
    private static byte Read8Handler26(uint address) => ReadHandlers8[26]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler26X86(uint address) => ReadHandlers8[26]!(address);

    [UnmanagedCallersOnly]
    private static byte Read8Handler27(uint address) => ReadHandlers8[27]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler27X86(uint address) => ReadHandlers8[27]!(address);

    [UnmanagedCallersOnly]
    private static byte Read8Handler28(uint address) => ReadHandlers8[28]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler28X86(uint address) => ReadHandlers8[28]!(address);

    [UnmanagedCallersOnly]
    private static byte Read8Handler29(uint address) => ReadHandlers8[29]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler29X86(uint address) => ReadHandlers8[29]!(address);

    [UnmanagedCallersOnly]
    private static byte Read8Handler30(uint address) => ReadHandlers8[30]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler30X86(uint address) => ReadHandlers8[30]!(address);

    [UnmanagedCallersOnly]
    private static byte Read8Handler31(uint address) => ReadHandlers8[31]!(address);

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvFastcall) })]
    private static byte Read8Handler31X86(uint address) => ReadHandlers8[31]!(address);

}
