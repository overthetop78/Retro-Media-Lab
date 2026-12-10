// Copyright 2014-2016 James Laird-Wah
// Copyright 2004-2006, 2013 Theo Berkau
// Translated from Yabause cd_drive.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using System.Diagnostics;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.Interfaces;
using RetroMediaLab.Chips.CPU.Hitachi.SH1;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;
using RetroMediaLab.Chips.Controllers.Sega;
using RetroMediaLab.Chips.Controllers.Sega.Interfaces;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Media;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Drive;

internal sealed partial class SaturnCdDrive(
    SaturnCdBlock cdBlock,
    SaturnSh7034 sh1,
    SaturnMemory memory,
    SaturnYgr ygr,
    SaturnCdBlock.CddaReceiver receiveCdda) : ISerialDevice
{

    private enum StatusOperation : byte
    {
        ReadToc = 0x04,
        Idle = 0x46,
        Stopped = 0x12,
        Seeking = 0x22,
        LidOpen = 0x80,
        NoDisc = 0x83,
        ReadingDataSectors = 0x36,
        ReadingAudioData = 0x34,
        Unknown = 0x30,
        SeekSecurityRing1 = 0xB2,
        SeekSecurityRing2 = 0xB6
    }

    private enum CommunicationState
    {
        NoTransfer,
        Reset,
        Started,
        SendingFirstByte,
        ByteFinished,
        FirstByteFinished,
        SendingByte,
        SendingByteFinished,
        Running,
        NewTransfer,
        WaitToOe,
        WaitToOeFirstByte,
        WaitToRxio
    }

    private SaturnCdDriveState _drive = new();
    private CommunicationState _communication;
    private SaturnCdInterface CdInterface => cdBlock.CdInterface;
}
