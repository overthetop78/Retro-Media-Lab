// Copyright 2015 Theo Berkau
// Translated from the audio interpreter in Yabause scspdsp.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using System.Numerics;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

internal sealed partial class ScspDsp
{
    private void SetMpro(ulong input, uint address) => _dsp.Mpro[address] = input;

    private void SetCoefficient(uint input, uint address) => _dsp.Coef[address] = unchecked((ushort)input);

    private void SetMemoryAddress(uint input, uint address) => _dsp.Madrs[address] = unchecked((ushort)input);

    private void SetRblRbp(uint rbl, uint rbp)
    {
        _dsp.Rbl = unchecked((int)rbl);
        _dsp.Rbp = unchecked((int)rbp);
    }

    private void SetExternalInputs(uint left, uint right)
    {
        _dsp.Exts[0] = unchecked((short)left);
        _dsp.Exts[1] = unchecked((short)right);
    }

    private void SetMix(uint channel, uint data) =>
        _dsp.Mixs[channel] = unchecked(_dsp.Mixs[channel] + (int)(data << 4)) & 0xFFFFF;

    private uint GetEffectOut(int index)
    {
        if (index < 16)
            return unchecked((uint)_dsp.Efreg[index]);
        else if (index == 16)
            return unchecked((uint)_dsp.Exts[0]);
        else if (index == 17)
            return unchecked((uint)_dsp.Exts[1]);

        return 0;
    }

    private uint GetCoefficient(uint address) => _dsp.Coef[address];
    private uint GetExternalInput(uint address) => unchecked((uint)_dsp.Exts[address]);
    private uint GetMemoryAddress(uint address) => _dsp.Madrs[address];
    private uint GetMems(uint address) => unchecked((uint)_dsp.Mems[address]);
    private ulong GetMpro(uint address) => _dsp.Mpro[address];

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
