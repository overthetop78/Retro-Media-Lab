using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MasterSystem;
internal sealed partial class MasterSystemIIMachine
{
    public byte PicoPage
    {
        get => 0;
        set
        {
        }
    }

    public Memory<byte> CdBackupRam => throw new NotSupportedException();
    public Memory<byte> CdCartridgeRam => throw new NotSupportedException();

    public void RefreshConfiguration(int overclockPercent = 100)
    {
        _sound.ConfigureChannels();
        _sound.ConfigurePsg(0, config.Sound.PsgPreamp, (_input.IoRegisters.Span[6]));
        _vdp.RefreshVideoConfiguration();
        _vdp.ViewportChanged |= 11;
        _vdp.ViewportX = system_hw == SystemHardware.GameGear && config.Video.gg_extra == 0 ? (config.Video.overscan & 2) != 0 ? 14 : -48 : (config.Video.overscan & 2) * 7;
        if (overclockPercent <= 0)
            throw new ArgumentOutOfRangeException(nameof(overclockPercent));
        _z80.SetCycleRatio(((uint)((100 << 16) / overclockPercent)), 16);
    }

    public void ConfigureInputPort(int port, byte system, byte padType)
    {
        _input.ConfiguredPadTypes[port] = padType;
        if (port < 2)
            _input.PortSystems[port] = system;
        _input.InitializeIo();
    }

    public void MountDisc(string path) => throw new NotSupportedException();
    public void UnmountDisc() => throw new NotSupportedException();
}
