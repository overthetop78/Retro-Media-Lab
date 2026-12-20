using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Services.Disk;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Services.Ports;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Services.Printer;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Constants.Sf7000Constants;
using System.IO;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Contracts;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Sf7000.Services;
internal sealed partial class Sf7000Machine
{
    private readonly byte[] _ipl = new byte[8192];
    private readonly Sf7000DiskDrive _drive = new();
    private readonly Sf7000PeripheralPorts _ports;
    private Sf7000PrintFile? _printer;
    private ulong _frameTick;
    private bool _iplVisible;
    internal Sf7000Machine(MachineResources resources) : this(SystemHardware.Sg1000, resources)
    {
        _ports = new Sf7000PeripheralPorts(null, ReadBoardPins, WriteBoardPins);
    }

    internal void LoadIpl(Func<int, Memory<byte>, int> read)
    {
        if (read(IplFirmwareId, _ipl) != _ipl.Length)
            throw new InvalidDataException("sf7000.rom");
    }

    private bool UsesComputerPpi => true;

    internal void SetDisk(string? path, bool writable = false) => _drive.Insert(path, writable);
    internal bool DiskHasChanges => _drive.HasChanges;

    internal void SaveDiskChanges() => _drive.Flush();
    internal void ConnectPrinter(string? directory)
    {
        Sf7000PrintFile? previous = _printer;
        _printer = new Sf7000PrintFile(directory);
        _ports.Printer = _printer;
        previous?.Dispose();
    }

    private void DisposeMachineDevices()
    {
        try
        {
            _drive.Dispose();
        }
        finally
        {
            _ports.Printer = null;
            _printer?.Dispose();
            _printer = null;
        }
    }

    private void ResetMachineDevices()
    {
        ResetComputerDevices();
        _frameTick = 0;
        _drive.Reset();
        _ports.Reset();
        _iplVisible = true;
        MapFlatZ80Memory(_ipl);
    }

    private void FinishMachineAudioFrame(uint cycles)
    {
        FinishComputerAudioFrame(cycles);
        _frameTick += cycles;
        _drive.Advance(_frameTick, MasterClock);
    }

    private byte ReadPort(uint port)
    {
        int address = (byte)port;
        if (address is < 0xE0 or > 0xE9)
            return ReadComputerPort(port);
        _drive.Advance(_frameTick + MachineZ80Cycles, MasterClock);
        return address switch
        {
            0xE0 => _drive.Controller.ReadMainStatus(),
            0xE1 => _drive.Controller.ReadFifo(),
            _ => _ports.TryRead(port, out byte value) ? value : byte.MaxValue
        };
    }

    private void WritePort(uint port, byte value)
    {
        int address = (byte)port;
        if (address is < 0xE0 or > 0xE9)
        {
            WriteComputerPort(port, value);
            return;
        }

        _drive.Advance(_frameTick + MachineZ80Cycles, MasterClock);
        if (address == 0xE1)
            _drive.Controller.WriteFifo(value);
        else
            _ports.TryWrite(port, value);
    }

    private byte ReadBoardPins() => (byte)((_drive.Controller.Irq ? 1 : 0) | (_drive.Index ? 4 : 0));
    private void WriteBoardPins(byte value, byte mask)
    {
        _drive.SetControl(value, mask);
        bool visible = (mask & value & 0x40) == 0;
        if (_iplVisible == visible)
            return;
        _iplVisible = visible;
        MapFlatZ80Memory(visible ? _ipl : null);
    }
}
