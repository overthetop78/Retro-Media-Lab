// Copyright 2003 Guillaume Duhamel
// Copyright 2004-2006 Theo Berkau
// Translated from Yabause cs2.c.
// SPDX-License-Identifier: GPL-2.0-or-later

using System.Buffers.Binary;
using RetroMediaLab.Chips.Controllers.Sega.Interfaces;
using System.IO;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.SaturnCdBlockState;
using static RetroMediaLab.Chips.Controllers.Sega.SaturnMemoryAccess;
using RetroMediaLab.Chips.Controllers.Sega;
using RetroMediaLab.Chips.CPU.Hitachi.SH1.Interfaces;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.Media;
using Block = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD.SaturnCdBlockState.Block;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.CD;

internal sealed partial class SaturnCdBlock : IDisposable, ISaturnABusDevice
{
    public delegate void CddaReceiver(ReadOnlySpan<byte> sector);

    public sealed record Connections(
        IReadOnlyList<SaturnCdInterface> CdInterfaces,
        SaturnCdInterface DummyCd,
        Action<string> ReportCdInitializationError,
        Action RecheckRegion,
        Func<string?, string?, int> InitializeNetlink,
        Action DeinitializeNetlink,
        Func<string?, string?, int> InitializeJapaneseModem,
        Action DeinitializeJapaneseModem,
        Action<uint> ExecuteNetlink,
        Action<uint> ExecuteJapaneseModem,
        CddaReceiver ReceiveCdda,
        Action ClearCdda,
        Action<bool> SetInterruptLine);

    private readonly Connections _connections;
    private SaturnCdBlockState? _area;
    private InitialProgram? _initialProgram;
    private uint _lastSubcodeFad;
    private ushort _subcodeGroup;
    private uint _systemResetMicroseconds;
    private uint _driveStartupMicroseconds;
    private uint _initialSeekMicroseconds;
    private uint _initialSeekFad;
    private uint _seekOriginFad;
    private uint _seekPauseFad;
    private bool _seekToPlayback;
    private bool _authenticatingDisc;
    private int _authenticationFilter;
    private bool _fileInfoValid;
    private enum InitialSeekPhase { None, Position, Seek, FirstSector }
    private InitialSeekPhase _initialSeekPhase;
    private enum EjectPhase { None, DiscChanged, FileSystemEnd, Waiting }
    private EjectPhase _ejectPhase;
    private uint _ejectMicroseconds;
    private readonly ushort[] _executingCommandData = new ushort[4];
    private bool _scanReverse;
    private int _scanCounter;
    private uint _scanSector;
    private uint? _playbackPositionFad;
    private uint? _subcodeRelativeFad;
    private SaturnCdBlockState Area => _area!;
    public SaturnCdInterface CdInterface => Area.CdInterface!;
    private uint ReportedFad => _playbackPositionFad ?? Area.Fad;

    public SaturnCdBlock(Connections connections)
    {
        _connections = connections;
    }

    private bool _mediaTrayOpen;

}
