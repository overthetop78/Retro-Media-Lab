using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Registers;

[StructLayout(LayoutKind.Sequential, Pack = Register16Constants.Pack)]
public struct Register16
{
    public ushort Word;
    public byte Low { readonly get => (byte)Word; set => Word = (ushort)((Word & Register16Constants.HighByteMask) | value); }
    public byte High { readonly get => (byte)(Word >> Register16Constants.ByteBits); set => Word = (ushort)((Word & Register16Constants.LowByteMask) | (value << Register16Constants.ByteBits)); }
    public static implicit operator ushort(Register16 register) => register.Word;
    public static implicit operator Register16(ushort value) => new() { Word = value };
}
