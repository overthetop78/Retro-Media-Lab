using System.IO;
using R = RetroMediaLab.Chips.Common.Dynarec.X64.Register;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private sealed record DspX64Frame(R[] Registers, int[] Pushes, int[] Pops, int Length)
    {
        internal byte[] WindowsInfo()
        {
            int size = DspUnwindHeaderBytes + Registers.Length * DspUnwindCodeBytes;
            var bytes = new byte[(size + DspUnwindAlignment - 1) & -DspUnwindAlignment];
            bytes[DspUnwindVersionOffset] = DspUnwindVersion;
            bytes[DspUnwindPrologueOffset] = checked((byte)Pushes[^1]);
            bytes[DspUnwindCountOffset] = checked((byte)Registers.Length);
            for (int i = 0; i < Registers.Length; i++)
            {
                int source = Registers.Length - 1 - i;
                bytes[DspUnwindHeaderBytes + i * DspUnwindCodeBytes] = checked((byte)Pushes[source]);
                bytes[DspUnwindHeaderBytes + i * DspUnwindCodeBytes + 1] = (byte)((byte)Registers[source] << DspRegisterShift);
            }
            return bytes;
        }
        private static byte DwarfRegister(R register) => register switch
        {
            R.Rbx => DspCfiRbxRegister,
            R.Rsi => DspCfiRsiRegister,
            R.Rdi => DspCfiRdiRegister,
            _ => (byte)register
        };
        internal byte[] LinuxInfo(nint address)
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            void Unsigned(uint value)
            {
                do
                {
                    byte part = (byte)(value & DspCfiUnsignedMask);
                    value >>= DspCfiUnsignedShift;
                    writer.Write(value == 0 ? part : (byte)(part | DspCfiUnsignedContinuation));
                } while (value != 0);
            }
            void Complete(long start)
            {
                while (stream.Position % DspStackWordBytes != 0) writer.Write((byte)0);
                long end = stream.Position;
                stream.Position = start;
                writer.Write(checked((uint)(end - start - sizeof(uint))));
                stream.Position = end;
            }
            writer.Write(0u);
            writer.Write(0u);
            writer.Write(DspUnwindVersion);
            foreach (char character in DspCfiAugmentation) writer.Write((byte)character);
            writer.Write((byte)0);
            Unsigned(1);
            writer.Write(DspCfiDataAlignment);
            writer.Write(DspCfiReturnRegister);
            Unsigned(1);
            writer.Write((byte)0);
            writer.Write(DspCfiDefineCfa); Unsigned(DspCfiStackRegister); Unsigned(DspStackWordBytes);
            writer.Write((byte)(DspCfiOffset | DspCfiReturnRegister)); Unsigned(1);
            Complete(0);
            long fde = stream.Position;
            writer.Write(0u);
            writer.Write(checked((uint)stream.Position));
            writer.Write((ulong)address);
            writer.Write((ulong)Length);
            Unsigned(0);
            int offset = 0;
            int stack = DspStackWordBytes;
            for (int i = 0; i < Registers.Length; i++)
            {
                writer.Write(DspCfiAdvanceLocation); writer.Write((uint)(Pushes[i] - offset)); offset = Pushes[i];
                stack += DspStackWordBytes;
                writer.Write(DspCfiDefineCfaOffset); Unsigned((uint)stack);
                writer.Write((byte)(DspCfiOffset | DwarfRegister(Registers[i]))); Unsigned((uint)(stack / DspStackWordBytes));
            }
            for (int i = 0; i < Registers.Length; i++)
            {
                writer.Write(DspCfiAdvanceLocation); writer.Write((uint)(Pops[i] - offset)); offset = Pops[i];
                writer.Write((byte)(DspCfiRestore | DwarfRegister(Registers[Registers.Length - 1 - i])));
                stack -= DspStackWordBytes;
                writer.Write(DspCfiDefineCfaOffset); Unsigned((uint)stack);
            }
            Complete(fde);
            writer.Write(0u);
            return stream.ToArray();
        }
    }
}
