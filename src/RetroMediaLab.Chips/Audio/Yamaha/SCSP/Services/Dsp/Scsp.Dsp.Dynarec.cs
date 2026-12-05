using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Common.Compilation.X64;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct NativeContext
        {
            public int Inputs, Shifted, YReg;
            public uint FrcReg, AdrsReg, MrdValue;
            public int NeedRead, NeedWrite;
            public uint IoAddr, WriteData, MdecCt;
            public int Rbl, Rbp;
            public uint RingMask, RingBase;
            public nint Temp, Mems, Mixs, Exts, Coef, Madrs, Efreg, Ram;
            public uint RamWords;
            public int SignedInput, ShifterOutput, TempValue, Exponent;
        }

        private X64CodeBuffer? _native64;
        private X86CodeBuffer? _native86;
        internal bool UseDynarec { get; set; }

        internal void Execute()
        {
            if (UseDynarec) ExecuteNative();
            else ExecuteInterpreter();
        }

        private void InvalidateNative()
        {
            _native64?.Dispose();
            _native64 = null;
            _native86?.Dispose();
            _native86 = null;
        }

        public void Dispose() => InvalidateNative();

        private unsafe void ExecuteNative()
        {
            if (!OperatingSystem.IsWindows())
                throw new PlatformNotSupportedException("The SCSP DSP native backend requires Windows x86 or x64.");
            Architecture architecture=RuntimeInformation.ProcessArchitecture;
            if(architecture==Architecture.X64)
                _native64 ??= X64CodeBuffer.Create(new X64Compiler().Compile(_decodedProgram),
                    X64Compiler.UnwindInfo);
            else if(architecture==Architecture.X86)
                _native86 ??= X86CodeBuffer.Create(new X86Compiler().Compile(_decodedProgram));
            else throw new PlatformNotSupportedException("The SCSP DSP native backend requires an x86 or x64 process.");
            DspState d = _dsp;
            NativeContext context = new()
            {
                Inputs=d.Inputs, Shifted=d.Shifted, YReg=d.YReg,
                FrcReg=d.FrcReg, AdrsReg=d.AdrsReg, MrdValue=d.MrdValue,
                NeedRead=d.NeedRead, NeedWrite=d.NeedWrite, IoAddr=d.IoAddr,
                WriteData=d.WriteData, MdecCt=d.MdecCt, Rbl=d.Rbl, Rbp=d.Rbp,
                RingMask=unchecked((0x2000u << d.Rbl)-1), RingBase=unchecked((uint)d.Rbp << 12),
                RamWords=(uint)(_soundRam.Length / 2)
            };
            fixed (int* temp=d.Temp, mems=d.Mems, mixs=d.Mixs)
            fixed (short* exts=d.Exts, effects=d.Efreg)
            fixed (ushort* coefficients=d.Coef, addresses=d.Madrs)
            fixed (byte* ram=_soundRam.Span)
            {
                context.Temp=(nint)temp; context.Mems=(nint)mems; context.Mixs=(nint)mixs;
                context.Exts=(nint)exts; context.Efreg=(nint)effects;
                context.Coef=(nint)coefficients; context.Madrs=(nint)addresses; context.Ram=(nint)ram;
                if(architecture==Architecture.X64) _native64!.Execute((nint)(&context),(nint)(&context));
                else _native86!.Execute((nint)(&context));
            }
            d.Inputs=context.Inputs; d.Shifted=context.Shifted; d.YReg=context.YReg;
            d.FrcReg=(ushort)context.FrcReg; d.AdrsReg=(ushort)context.AdrsReg;
            d.MrdValue=context.MrdValue; d.NeedRead=context.NeedRead; d.NeedWrite=context.NeedWrite;
            d.IoAddr=context.IoAddr; d.WriteData=(ushort)context.WriteData;
            if (d.MdecCt == 0) d.MdecCt=0x2000u << d.Rbl;
            d.MdecCt--;
            Array.Clear(d.Mixs);
        }
    }
}
