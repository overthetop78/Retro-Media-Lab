using System.Numerics;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        internal void SetMpro(ulong input, uint address)
        {
            if (_dsp.Mpro[address] == input) return;
            _dsp.Mpro[address] = input;
            _decodedProgram[address] = new Scsp.Dsp.Instruction(input);
        }

        internal void SetCoefficient(uint input, uint address) => _dsp.Coef[address] = unchecked((ushort)input);

        internal void SetMemoryAddress(uint input, uint address) => _dsp.Madrs[address] = unchecked((ushort)input);

        internal void SetRblRbp(uint rbl, uint rbp)
        {
            _dsp.Rbl = unchecked((int)rbl);
            _dsp.Rbp = unchecked((int)rbp);
        }

        internal void SetExternalInputs(uint left, uint right)
        {
            _dsp.Exts[0] = unchecked((short)left);
            _dsp.Exts[1] = unchecked((short)right);
        }

        internal void SetMix(uint channel, uint data) =>
            _dsp.Mixs[channel] = unchecked(_dsp.Mixs[channel] + (int)(data << 4)) & 0xFFFFF;

        internal void AccumulateMix20(uint channel, uint value) =>
            _dsp.Mixs[channel] = unchecked(_dsp.Mixs[channel] + (int)value) & 0xFFFFF;

        internal uint GetEffectOut(int index)
        {
            if (index < 16)
                return unchecked((uint)_dsp.Efreg[index]);
            else if (index == 16)
                return unchecked((uint)_dsp.Exts[0]);
            else if (index == 17)
                return unchecked((uint)_dsp.Exts[1]);

            return 0;
        }

        internal uint GetCoefficient(uint address) => _dsp.Coef[address];
        internal uint GetExternalInput(uint address) => unchecked((uint)_dsp.Exts[address]);
        internal uint GetMemoryAddress(uint address) => _dsp.Madrs[address];
        internal uint GetMems(uint address) => unchecked((uint)_dsp.Mems[address]);
        internal ulong GetMpro(uint address) => _dsp.Mpro[address];

        // DSP data register layout from Mednafen scsp.inc.
        internal ushort AccessDataRegister(uint address, ushort? writeValue = null)
        {
            if (address < 0xE00)
                return AccessSplitRegister(ref _dsp.Temp[(address & 0x1FF) >> 2], address, 8, writeValue);
            if (address < 0xE80)
                return AccessSplitRegister(ref _dsp.Mems[(address & 0x7F) >> 2], address, 8, writeValue);
            if (address < 0xEC0)
                return AccessSplitRegister(ref _dsp.Mixs[(address & 0x3F) >> 2], address, 4, writeValue);
            if (address < 0xEE0)
            {
                uint index = (address & 0x1F) >> 1;
                if (writeValue is ushort data)
                    _dsp.Efreg[index] = unchecked((short)data);
                return unchecked((ushort)_dsp.Efreg[index]);
            }
            return unchecked((ushort)_dsp.Exts[(address & 3) >> 1]);
        }

        private static ushort AccessSplitRegister(ref int register, uint address, int lowBits, ushort? writeValue)
        {
            bool upperWord = (address & 2) != 0;
            int shift = upperWord ? lowBits : 0;
            int mask = upperWord ? 0xFFFF << shift : (1 << lowBits) - 1;
            if (writeValue is ushort data)
                register = (register & ~mask) | ((data << shift) & mask);
            return (ushort)((register & mask) >> shift);
        }

    }
}
