using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;
using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using RetroMediaLab.Chips.Controllers.NEC.Holly;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Naomi.Hardware.Serial;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Arcade;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Network.Interfaces;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Bba;
using RetroMediaLab.Chips.Memory.Flash;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Memory;

internal sealed unsafe partial class DreamcastMemoryMap : ISh4MemoryMap, IHollyAddressMap
{
    private readonly Sh4Machine _sh4;
    private readonly AicaMachine _aica;
    private readonly NaomiSerialIds serialIds;

    internal DreamcastMemoryMap(Sh4Machine sh4, NaomiSerialIds serialIds, AicaMachine aica)
    {
        ArgumentNullException.ThrowIfNull(sh4);
        ArgumentNullException.ThrowIfNull(serialIds);
        ArgumentNullException.ThrowIfNull(aica);
        _sh4 = sh4;
        _aica = aica;
        this.serialIds = serialIds;
        Vram = new VramWatcher(this);
        Aram = new AicaRamWatcher(this);
        ElanRam = new ElanRamWatcher(this);
    }

    private HollyChip _holly = null!;
    internal void BindHolly(HollyChip holly) => _holly = holly;

    private int _area0Handler;
    private int _area0MirrorHandler;

    public bool TryReadCode(uint address, uint size, out uint value)
    {
        value = 0;
        if (address >> 24 != 0xA0 || size is not (1 or 2 or 4)
            || (address & (size - 1)) != 0 || !_sh4.IsMappedMemoryHandler(address, _area0Handler))
            return false;
        return DreamcastNvMemory.TryReadRomLiteral(address & 0x00FFFFFF, size, out value);
    }

    private T ReadArea0<T>(uint physicalAddress, Sh4PlatformSystem system, bool mirror)
        where T : unmanaged, IBinaryInteger<T>
    {
        uint size = (uint)sizeof(T);
        uint address = physicalAddress & Area0AddressMask;
        uint area = address >> 21;

        switch (area)
        {
            case 0:
                if (address < (system == Sh4PlatformSystem.Atomiswave ? 0x20000u : 0x200000u))
                {
                    if (mirror)
                    {
                        Trace.TraceInformation($"Read from area0 BIOS mirror [Unassigned], addr={address:x}");
                        return T.Zero;
                    }
                    return T.CreateTruncating(DreamcastNvMemory.ReadBios(address, size));
                }
                break;

            case 1:
                if (system != Sh4PlatformSystem.SystemSp && address < 0x00200000 + _sh4.Platform.FlashSize)
                {
                    if (mirror)
                    {
                        Trace.TraceInformation($"Read from area0 Flash mirror [Unassigned], addr={address:x}");
                        return T.Zero;
                    }
                    return T.CreateTruncating(DreamcastNvMemory.ReadFlash(address, size));
                }
                break;

            case 2:
                if (address >= 0x005f7000 && address <= 0x005f70ff)
                {
                    if (system == Sh4PlatformSystem.Dreamcast)
                        return T.CreateTruncating(_holly.ReadG1DeviceRegister(address, size));
                    return T.CreateTruncating(DreamcastArcadeDevices.Require(system).ReadGdPort(address, size));
                }
                if (address >= 0x005f6800 && address <= 0x005f7cff)
                    return T.CreateTruncating(_holly.Read(physicalAddress));
                if (address >= 0x005f8000 && address <= 0x005f9fff)
                {
                    if (size != 4)
                        return T.Zero;
                    return T.CreateTruncating(_holly.ReadGraphicsRegister(physicalAddress));
                }
                break;

            case 3:
                if (address <= 0x006007ff)
                {
                    if (system == Sh4PlatformSystem.Dreamcast)
                    {
                        if (!DreamcastOptions.EmulateBba.Value)
                            return T.CreateTruncating(DreamcastNetwork.Modem.Read(address, size));
                        return T.Zero;
                    }
                    if (system == Sh4PlatformSystem.Atomiswave)
                        return T.CreateTruncating(DreamcastArcadeDevices.Require(system).ReadModemPort(address, size));
                }
                if (address >= 0x00700000 && address <= 0x00707fff)
                    return _aica.ReadAicaRegister<T>(address);
                if (address >= 0x00710000 && address <= 0x0071000b)
                    return _aica.ReadRtcRegister<T>(address);
                break;

            case 4:
            case 5:
            case 6:
            case 7:
                return Unsafe.ReadUnaligned<T>(_aica.Ram + (address & _sh4.Platform.AramMask & ~(size - 1)));

            default:
                if (system is Sh4PlatformSystem.Naomi or Sh4PlatformSystem.Naomi2)
                    return T.CreateTruncating(DreamcastArcadeDevices.Require(system).ReadExternalMemory(address, size));
                if (system == Sh4PlatformSystem.SystemSp)
                    return T.CreateTruncating(DreamcastArcadeDevices.Require(system).ReadExternalMemory(address, size));
                if (DreamcastOptions.EmulateBba.Value)
                    return T.CreateTruncating(DreamcastNetwork.ReadBroadbandMemory(address, size));
                return T.Zero;
        }
        Trace.TraceInformation($"Read from area0<{size}> not implemented [Unassigned], addr={address:x}");
        return T.Zero;
    }

    private void WriteArea0<T>(uint physicalAddress, T data, Sh4PlatformSystem system, bool mirror)
        where T : unmanaged, IBinaryInteger<T>
    {
        uint size = (uint)sizeof(T);
        uint address = physicalAddress & Area0AddressMask;
        uint area = address >> 21;
        uint value = uint.CreateTruncating(data);

        switch (area)
        {
            case 0:
                if (!mirror)
                {
                    if (system == Sh4PlatformSystem.Atomiswave)
                    {
                        if (address < 0x20000)
                        {
                            _sh4.NotifyInstructionWrite(0, _sh4.Platform.BiosSize);
                            DreamcastNvMemory.WriteAwBios(address, value, size);
                            return;
                        }
                    }
                    else if (address < 0x200000)
                    {
                        Trace.TraceInformation($"Write to [Boot ROM] is not possible, addr={address:x}, data={value:x}, size={size}");
                        return;
                    }
                }
                break;

            case 1:
                if (!mirror && address < 0x00200000 + _sh4.Platform.FlashSize)
                {
                    _sh4.NotifyInstructionWrite(NvMemoryWindowStart, _sh4.Platform.FlashSize);
                    DreamcastNvMemory.WriteFlash(address, value, size);
                    return;
                }
                break;

            case 2:
                if (address >= 0x005f7000 && address <= 0x005f70ff)
                {
                    if (system == Sh4PlatformSystem.Dreamcast)
                        _holly.WriteG1DeviceRegister(address, value, size);
                    else
                        DreamcastArcadeDevices.Require(system).WriteGdPort(address, value, size);
                    return;
                }
                if (address >= 0x005f6800 && address <= 0x005f7cff)
                {
                    _holly.Write(physicalAddress, value);
                    return;
                }
                if (address >= 0x005f8000 && address <= 0x005f9fff && size == 4)
                {
                    _holly.WriteGraphicsRegister(physicalAddress, value);
                    return;
                }
                break;

            case 3:
                if (address <= 0x006007ff)
                {
                    if (system == Sh4PlatformSystem.Dreamcast)
                    {
                        if (!DreamcastOptions.EmulateBba.Value)
                            DreamcastNetwork.Modem.Write(address, value, size);
                        return;
                    }
                    if (system == Sh4PlatformSystem.Atomiswave)
                    {
                        DreamcastArcadeDevices.Require(system).WriteModemPort(address, value, size);
                        return;
                    }
                }
                if (address >= 0x00700000 && address <= 0x00707fff)
                {
                    _aica.WriteAicaRegister(address, data);
                    return;
                }
                if (address >= 0x00710000 && address <= 0x0071000b)
                {
                    _aica.WriteRtcRegister(address, data);
                    return;
                }
                break;

            case 4:
            case 5:
            case 6:
            case 7:
                Unsafe.WriteUnaligned(_aica.Ram + (address & _sh4.Platform.AramMask & ~(size - 1)), data);
                return;

            default:
                if (system is Sh4PlatformSystem.Naomi or Sh4PlatformSystem.Naomi2)
                    DreamcastArcadeDevices.Require(system).WriteExternalMemory(address, value, size);
                else if (system == Sh4PlatformSystem.SystemSp)
                    DreamcastArcadeDevices.Require(system).WriteExternalMemory(address, value, size);
                else if (DreamcastOptions.EmulateBba.Value)
                    DreamcastNetwork.WriteBroadbandMemory(address, value, size);
                return;
        }
        Trace.TraceInformation($"Write to area0_32 not implemented [Unassigned], addr={address:x},data={value:x},size={size}");
    }

    private void InitializeExternalPorts()
    {
        serialIds.Initialize();
        DreamcastArcadeDevices.Find(_sh4.Platform.System)?.InitRegisters();
    }

    private void ResetExternalPorts(bool hard)
    {
        if (_sh4.Platform.IsConsole)
            _holly.ResetG1Device(hard);
        else
        {
            DreamcastArcadeDevices.Require(_sh4.Platform.System).ResetRegisters(hard);
            if (hard)
                serialIds.Reset();
        }
    }

    private void TerminateExternalPorts() =>
        DreamcastArcadeDevices.Find(_sh4.Platform.System)?.TerminateRegisters();

    public void Initialize()
    {
        _holly.Initialize(InitializeExternalPorts);
        DreamcastNvMemory.Init();
    }

    public void Reset(bool hard)
    {
        if (hard) _sh4.MainRamRegion.Zero();
        if (hard)
        {
            DreamcastNvMemory.Term();
            DreamcastNvMemory.Init();
        }
        else
        {
            DreamcastNvMemory.Reset();
        }
        _holly.Reset(hard, ResetExternalPorts);
    }

    public void Terminate()
    {
        try
        {
            DreamcastNvMemory.Term();
        }
        finally
        {
            _holly.Terminate(TerminateExternalPorts);
        }
    }

    public void InitializeMap()
    {
        switch (_sh4.Platform.System)
        {
            default:
            case Sh4PlatformSystem.Dreamcast:
                _area0Handler = RegisterArea0Handler(Sh4PlatformSystem.Dreamcast, false);
                _area0MirrorHandler = RegisterArea0Handler(Sh4PlatformSystem.Dreamcast, true);
                break;

            case Sh4PlatformSystem.Naomi:
                _area0Handler = RegisterArea0Handler(Sh4PlatformSystem.Naomi, false);
                _area0MirrorHandler = RegisterArea0Handler(Sh4PlatformSystem.Naomi, true);
                break;

            case Sh4PlatformSystem.Naomi2:
                _area0Handler = RegisterArea0Handler(Sh4PlatformSystem.Naomi2, false);
                _area0MirrorHandler = RegisterArea0Handler(Sh4PlatformSystem.Naomi2, true);
                break;

            case Sh4PlatformSystem.Atomiswave:
                _area0Handler = RegisterArea0Handler(Sh4PlatformSystem.Atomiswave, false);
                _area0MirrorHandler = RegisterArea0Handler(Sh4PlatformSystem.Atomiswave, true);
                break;

            case Sh4PlatformSystem.SystemSp:
                _area0Handler = RegisterArea0Handler(Sh4PlatformSystem.SystemSp, false);
                _area0MirrorHandler = RegisterArea0Handler(Sh4PlatformSystem.SystemSp, true);
                break;
        }
        InitializeArea1Map();
        _holly.InitializeGeometryMemoryMap(this);
        InitializeArea3Map();
        InitializeArea4Map();
        InitializeArea5Map();
    }

    private int RegisterArea0Handler(Sh4PlatformSystem system, bool mirror)
    {
        return _sh4.RegisterMemoryHandler(
            address => ReadArea0<byte>(address, system, mirror),
            address => ReadArea0<ushort>(address, system, mirror),
            address => ReadArea0<uint>(address, system, mirror),
            (address, data) => WriteArea0(address, data, system, mirror),
            (address, data) => WriteArea0(address, data, system, mirror),
            (address, data) => WriteArea0(address, data, system, mirror));
    }

    public void Map(uint baseAddress)
    {
        _sh4.MapMemoryHandler(_area0Handler, 0x00 | baseAddress, 0x01 | baseAddress);
        _sh4.MapMemoryHandler(_area0MirrorHandler, 0x02 | baseAddress, 0x03 | baseAddress);
        MapArea1(baseAddress);
        _holly.MapGeometryMemory(baseAddress);
        MapArea3(baseAddress);
        MapArea4(baseAddress);
        MapArea5(baseAddress);
    }
    public bool TryGetCodeMemory(uint address, uint length, out ReadOnlyMemory<byte> memory)
    {
        memory = default;
        if (!_sh4.IsMappedMemoryHandler(address, _area0Handler))
            return false;
        return DreamcastNvMemory.TryGetRomCodeMemory(address & Area0AddressMask, length, out memory);
    }

}
