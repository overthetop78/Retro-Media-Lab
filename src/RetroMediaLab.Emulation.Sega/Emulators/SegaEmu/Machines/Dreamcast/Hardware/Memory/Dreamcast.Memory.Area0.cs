using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;
using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using RetroMediaLab.Chips.Controllers.NEC.Holly;
using RetroMediaLab.Emulation.Sega.Common.Exceptions;
using RetroMediaLab.Emulation.Sega.Common.Constants;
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
    private readonly DreamcastNvMemory _nvMemory;
    private readonly DreamcastNetwork _network;
    private readonly DreamcastOptions _options;
    private readonly AicaMachine _aica;
    private readonly Action _synchronizeAudio;

    internal DreamcastMemoryMap(Sh4Machine sh4, AicaMachine aica, DreamcastNvMemory nvMemory, DreamcastNetwork network, DreamcastOptions options, Action synchronizeAudio)
    {
        ArgumentNullException.ThrowIfNull(sh4);
        ArgumentNullException.ThrowIfNull(aica);
        ArgumentNullException.ThrowIfNull(nvMemory);
        ArgumentNullException.ThrowIfNull(network);
        ArgumentNullException.ThrowIfNull(options);
        _options = options;
        _network = network;
        _nvMemory = nvMemory;
        _sh4 = sh4;
        _aica = aica;
        ArgumentNullException.ThrowIfNull(synchronizeAudio);
        _synchronizeAudio = synchronizeAudio;
        Vram = new VramWatcher(this);
        Aram = new AicaRamWatcher(this);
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
        return _nvMemory.TryReadRomLiteral(address & 0x00FFFFFF, size, out value);
    }

    private T ReadArea0<T>(uint physicalAddress, bool mirror)
        where T : unmanaged, IBinaryInteger<T>
    {
        uint size = (uint)sizeof(T);
        uint address = physicalAddress & Area0AddressMask;
        uint area = address >> 21;

        switch (area)
        {
            case 0:
                if (address < 0x200000u)
                {
                    if (mirror)
                    {
                        Trace.TraceInformation(ExceptionText.Get(CoreErrorResourceKeys.MemoryBiosMirrorRead, address));
                        return T.Zero;
                    }
                    return T.CreateTruncating(_nvMemory.ReadBios(address, size));
                }
                break;

            case 1:
                if (address < 0x00200000 + _sh4.Platform.FlashSize)
                {
                    if (mirror)
                    {
                        Trace.TraceInformation(ExceptionText.Get(CoreErrorResourceKeys.MemoryFlashMirrorRead, address));
                        return T.Zero;
                    }
                    return T.CreateTruncating(_nvMemory.ReadFlash(address, size));
                }
                break;

            case 2:
                if (address >= 0x005f7000 && address <= 0x005f70ff)
                {
                    return T.CreateTruncating(_holly.ReadG1DeviceRegister(address, size));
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
                    if (!_options.EmulateBba.Value)
                        return T.CreateTruncating(_network.Modem.Read(address, size));
                    return T.Zero;
                }
                if (address >= 0x00700000 && address <= 0x00707fff)
                {
                    _synchronizeAudio();
                    return _aica.ReadAicaRegister<T>(address);
                }
                if (address >= 0x00710000 && address <= 0x0071000b)
                    return _aica.ReadRtcRegister<T>(address);
                break;

            case 4:
            case 5:
            case 6:
            case 7:
                _synchronizeAudio();
                return Unsafe.ReadUnaligned<T>(_aica.Ram + (address & _sh4.Platform.AramMask & ~(size - 1)));

            default:
                if (_options.EmulateBba.Value)
                    return T.CreateTruncating(_network.ReadBroadbandMemory(address, size));
                return T.Zero;
        }
        Trace.TraceInformation(ExceptionText.Get(CoreErrorResourceKeys.MemoryArea0Read, size, address));
        return T.Zero;
    }

    private void WriteArea0<T>(uint physicalAddress, T data, bool mirror)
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
                    if (address < 0x200000)
                    {
                        Trace.TraceInformation(ExceptionText.Get(CoreErrorResourceKeys.MemoryBootRomWrite, address, value, size));
                        return;
                    }
                }
                break;

            case 1:
                if (!mirror && address < 0x00200000 + _sh4.Platform.FlashSize)
                {
                    _sh4.NotifyInstructionWrite(NvMemoryWindowStart, _sh4.Platform.FlashSize);
                    _nvMemory.WriteFlash(address, value, size);
                    return;
                }
                break;

            case 2:
                if (address >= 0x005f7000 && address <= 0x005f70ff)
                {
                    _holly.WriteG1DeviceRegister(address, value, size);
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
                    if (!_options.EmulateBba.Value)
                        _network.Modem.Write(address, value, size);
                    return;
                }
                if (address >= 0x00700000 && address <= 0x00707fff)
                {
                    _synchronizeAudio();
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
                _synchronizeAudio();
                Unsafe.WriteUnaligned(_aica.Ram + (address & _sh4.Platform.AramMask & ~(size - 1)), data);
                return;

            default:
                if (_options.EmulateBba.Value)
                    _network.WriteBroadbandMemory(address, value, size);
                return;
        }
        Trace.TraceInformation(ExceptionText.Get(CoreErrorResourceKeys.MemoryArea0Write, address, value, size));
    }

    public void Initialize()
    {
        _holly.Initialize();
        _nvMemory.Init();
    }

    public void Reset(bool hard)
    {
        if (hard) _sh4.MainRamRegion.Zero();
        if (hard)
        {
            _nvMemory.Term();
            _nvMemory.Init();
        }
        else
        {
            _nvMemory.Reset();
        }
        _holly.Reset(hard, _holly.ResetG1Device);
    }

    public void Terminate()
    {
        try
        {
            _nvMemory.Term();
        }
        finally
        {
            _holly.Terminate();
        }
    }

    public void InitializeMap()
    {
        if (_sh4.Platform.System != Sh4PlatformSystem.Dreamcast)
            throw new NotSupportedException(ErrorMessages.ContentRefused());
        _area0Handler = RegisterArea0Handler(false);
        _area0MirrorHandler = RegisterArea0Handler(true);
        InitializeArea1Map();
        _holly.InitializeGeometryMemoryMap(this);
        InitializeArea4Map();
        InitializeArea5Map();
    }

    private int RegisterArea0Handler(bool mirror)
    {
        return _sh4.RegisterMemoryHandler(
            address => ReadArea0<byte>(address, mirror),
            address => ReadArea0<ushort>(address, mirror),
            address => ReadArea0<uint>(address, mirror),
            (address, data) => WriteArea0(address, data, mirror),
            (address, data) => WriteArea0(address, data, mirror),
            (address, data) => WriteArea0(address, data, mirror));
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
        return _nvMemory.TryGetRomCodeMemory(address & Area0AddressMask, length, out memory);
    }

}
