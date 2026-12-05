// Copyright 2004 Stephane Dallongeville
// Copyright 2004-2006 Theo Berkau
// Translated from the SCSP bus and register access routines in Yabause scsp.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using RetroMediaLab.Chips.CPU.Motorola.M68000;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    // Transfer loop from Mednafen scsp.inc, SS_SCSP::RunDMA.
    private void CompleteLegacyDma()
    {
        if (_dmaActive)
            return;

        uint memoryAddress = (uint)_dmaMemoryAddress;
        uint registerAddress = (uint)_dmaRegisterAddress;
        int length = _dmaLength;
        bool registersToRam = (_dmaFlags & 0x20) != 0;
        bool gate = (_dmaFlags & 0x40) != 0;

        _dmaActive = true;
        try
        {
            while (length != 0)
            {
                if (registersToRam)
                {
                    ushort value = ReadWord(registerAddress);
                    if (gate)
                        value = 0;

                    if (memoryAddress < _soundRam.Length)
                    {
                        T2WriteWord(_soundRam, memoryAddress, value);
                        _soundCpu.WriteNotify(memoryAddress, 2);
                    }
                }
                else
                {
                    ushort value = memoryAddress < _soundRam.Length ? T2ReadWord(_soundRam, memoryAddress) : (ushort)0;
                    if (gate)
                        value = 0;

                    WriteWordDirect(registerAddress, value);
                }

                registerAddress = (registerAddress + 2) & 0xFFE;
                memoryAddress = (memoryAddress + 2) & 0xFFFFE;
                length -= 2;
            }
        }
        finally
        {
            _dmaActive = false;
        }

        _dmaFlags &= ~0x10;
        _registerRam[0x416 ^ 3] &= 0xE0;
        SoundInterrupt(0x10);
        MainInterrupt(0x10);
    }

    // scsp2.c, ScspDoDMA.
    private void ExecuteScsp2Dma()
    {
        if (_dmaActive)
            return;

        uint memoryAddress = (uint)_dmaMemoryAddress & SoundCpuRamMask;
        _dmaActive = true;
        try
        {
            if ((_dmaFlags & 0x20) != 0)
            {
                if ((_dmaFlags & 0x40) != 0)
                {
                    for (int i = 0; i < _dmaLength; i += 2)
                        WriteWordDirect((uint)(_dmaRegisterAddress + i), 0);
                }
                else
                {
                    for (int i = 0; i < _dmaLength && memoryAddress + (uint)i < _soundRam.Length; i += 2)
                        WriteWordDirect((uint)(_dmaRegisterAddress + i), T2ReadWord(_soundRam, memoryAddress + (uint)i));
                }
            }
            else
            {
                int length = Math.Min(_dmaLength, _soundRam.Length - (int)memoryAddress);
                if ((_dmaFlags & 0x40) != 0)
                    _soundRam.AsSpan((int)memoryAddress, length).Clear();
                else
                {
                    for (int i = 0; i < length; i += 2)
                        T2WriteWord(_soundRam, memoryAddress + (uint)i, ReadWord((uint)(_dmaRegisterAddress + i)));
                }
                _soundCpu.WriteNotify(memoryAddress, (uint)length);
            }
        }
        finally
        {
            _dmaActive = false;
            _dmaFlags &= ~0x10;
            _registerRam[0x400 + (0x16 ^ 3)] &= 0xEF;
        }

        MainInterrupt(0x10);
        SoundInterrupt(0x10);
    }

}
