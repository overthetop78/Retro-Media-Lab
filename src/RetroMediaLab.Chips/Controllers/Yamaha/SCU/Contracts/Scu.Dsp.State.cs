using System;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private uint _dspClockRemainder;
    private DspHardwareState _dspHardware = new() { JumpAddress = uint.MaxValue };
    private struct ProgramControl
    {
        public uint All;
        public uint P { readonly get => All & 0xFF; set => All = (All & ~0xFFu) | (value & 0xFF); }
        public uint LE { readonly get => GetBit(15); set => SetBit(15, value); }
        public uint EX { readonly get => GetBit(16); set => SetBit(16, value); }
        public uint ES { readonly get => GetBit(17); set => SetBit(17, value); }
        public uint E { readonly get => GetBit(18); set => SetBit(18, value); }
        public uint V { readonly get => GetBit(19); set => SetBit(19, value); }
        public uint C { readonly get => GetBit(20); set => SetBit(20, value); }
        public uint Z { readonly get => GetBit(21); set => SetBit(21, value); }
        public uint S { readonly get => GetBit(22); set => SetBit(22, value); }
        public uint T0 { readonly get => GetBit(23); set => SetBit(23, value); }
        public uint EP { readonly get => GetBit(25); set => SetBit(25, value); }
        public uint PR { readonly get => GetBit(26); set => SetBit(26, value); }

        private readonly uint GetBit(int bit) => (All >> bit) & 1;
        private void SetBit(int bit, uint value) => All = (All & ~(1u << bit)) | ((value & 1) << bit);
    }

    private struct DspValue
    {
        public long All;
        public int L { readonly get => unchecked((int)All); set => All = (All & ~0xFFFFFFFFL) | unchecked((uint)value); }
        public short H { readonly get => unchecked((short)(All >> 32)); set => All = (All & ~0xFFFF00000000L) | ((long)unchecked((ushort)value) << 32); }
    }

    private sealed class DspRegisters
    {
        public readonly uint[] ProgramRam = new uint[DspProgramWords];
        public readonly uint[, ] MD = new uint[DspDataBankCount, DspDataBankWords];
    }

    private sealed record DspInterface(Action<uint> SetProgram, Action<uint> SetDataAddress, Action<uint> SetDataRamData, Action<uint> SetProgramControl, Func<uint> GetProgramControl, Func<uint> GetDataRam);
}
