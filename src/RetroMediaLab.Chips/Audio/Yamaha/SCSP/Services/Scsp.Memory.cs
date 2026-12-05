// Copyright 2004 Stephane Dallongeville
// Copyright 2004-2006 Theo Berkau
// Translated from the SCSP bus and register access routines in Yabause scsp.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal Span<byte> DmaSoundRam => _soundRam;

    internal void NotifyDmaSoundRamWrite(uint address, uint length) => _soundCpu.WriteNotify(address, length);

    public byte SoundRamReadByte(uint address)
    {
        if (_useScsp2)
        {
            address &= SoundCpuRamMask;
            return T2ReadByte(_soundRam, address);
        }

        address &= 0xFFFFF;

        if (_mem4b == 0)
            address &= 0x3FFFF;
        else if (address > 0x7FFFF)
            return byte.MaxValue;

        return T2ReadByte(_soundRam, address);
    }

    public void SoundRamWriteByte(uint address, byte value)
    {
        if (_useScsp2)
        {
            address &= SoundCpuRamMask;
            T2WriteByte(_soundRam, address, value);
            _soundCpu.WriteNotify(address, 1);
            return;
        }

        address &= 0xFFFFF;

        if (_mem4b == 0)
            address &= 0x3FFFF;
        else if (address > 0x7FFFF)
            return;

        T2WriteByte(_soundRam, address, value);
        _soundCpu.WriteNotify(address, 1);
    }

    public ushort SoundRamReadWord(uint address)
    {
        if (_useScsp2)
        {
            address &= SoundCpuRamMask;
            return T2ReadWord(_soundRam, address);
        }

        address &= 0xFFFFF;

        if (_mem4b == 0)
            address &= 0x3FFFF;
        else if (address > 0x7FFFF)
            return ushort.MaxValue;

        return T2ReadWord(_soundRam, address);
    }

    public void SoundRamWriteWord(uint address, ushort value)
    {
        if (_useScsp2)
        {
            address &= SoundCpuRamMask;
            T2WriteWord(_soundRam, address, value);
            _soundCpu.WriteNotify(address, 2);
            return;
        }

        address &= 0xFFFFF;

        if (_mem4b == 0)
            address &= 0x3FFFF;
        else if (address > 0x7FFFF)
            return;

        T2WriteWord(_soundRam, address, value);
        _soundCpu.WriteNotify(address, 2);
    }

    public uint SoundRamReadLong(uint address)
    {
        if (_useScsp2)
        {
            address &= SoundCpuRamMask;
            return T2ReadLong(_soundRam, address);
        }

        address &= 0xFFFFF;

        if (_mem4b == 0)
            address &= 0x3FFFF;
        else if (address > 0x7FFFF)
            return uint.MaxValue;

        return T2ReadLong(_soundRam, address);
    }

    public void SoundRamWriteLong(uint address, uint value)
    {
        if (_useScsp2)
        {
            address &= SoundCpuRamMask;
            T2WriteLong(_soundRam, address, value);
            _soundCpu.WriteNotify(address, 4);
            return;
        }

        address &= 0xFFFFF;

        if (_mem4b == 0)
            address &= 0x3FFFF;
        else if (address > 0x7FFFF)
            return;

        T2WriteLong(_soundRam, address, value);
        _soundCpu.WriteNotify(address, 4);
    }

}
