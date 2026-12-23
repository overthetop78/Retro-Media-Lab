using RetroMediaLab.Emulation.Sega.Common.Constants;
using RetroMediaLab.Emulation.Sega.Common.Exceptions;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Memory;

internal sealed unsafe partial class DreamcastMemoryMap
{
    private int _area1Video32;

    private void InitializeArea1Map()
    {
        _area1Video32 = _sh4.RegisterMemoryHandler(
            _holly.ReadVideoMemory<byte>, _holly.ReadVideoMemory<ushort>, _holly.ReadVideoMemory<uint>,
            (address, value) => _holly.WriteVideoMemory(address, value),
            (address, value) => _holly.WriteVideoMemory(address, value),
            (address, value) => _holly.WriteVideoMemory(address, value));
    }

    private void MapArea1(uint region)
    {
        _sh4.MapMemoryBlock((nuint)_holly.VideoRamPointer, 0x04 | region, 0x04 | region, _holly.VideoRamMask);
        _sh4.MapMemoryHandler(_area1Video32, 0x05 | region, 0x05 | region);
        _sh4.MirrorMemoryMapping(0x06 | region, 0x04 | region, 0x02);
    }

    private unsafe void MapArea3(uint region)
    {
        _sh4.MapMemoryBlockMirror((nuint)Unsafe.AsPointer(ref _sh4.MainRamRegion[0]), 0x0C | region, 0x0F | region, _sh4.Platform.RamSize);
    }

    private int _area4Lower;
    private int _area4Upper;

    private void InitializeArea4Map()
    {
        _area4Lower = _sh4.RegisterMemoryHandler(
            address => _holly.ReadGraphicsStream<byte>(address, false),
            address => _holly.ReadGraphicsStream<ushort>(address, false),
            address => _holly.ReadGraphicsStream<uint>(address, false),
            (address, data) => _holly.WriteGraphicsStream<byte>(address, data, false),
            (address, data) => _holly.WriteGraphicsStream<ushort>(address, data, false),
            (address, data) => _holly.WriteGraphicsStream<uint>(address, data, false));
        _area4Upper = _sh4.RegisterMemoryHandler(
            address => _holly.ReadGraphicsStream<byte>(address, true),
            address => _holly.ReadGraphicsStream<ushort>(address, true),
            address => _holly.ReadGraphicsStream<uint>(address, true),
            (address, data) => _holly.WriteGraphicsStream<byte>(address, data, true),
            (address, data) => _holly.WriteGraphicsStream<ushort>(address, data, true),
            (address, data) => _holly.WriteGraphicsStream<uint>(address, data, true));
    }

    private void MapArea4(uint region)
    {
        _sh4.MapMemoryHandler(_area4Lower, 0x11 | region, 0x11 | region);
        _sh4.MapMemoryHandler(_area4Upper, 0x13 | region, 0x13 | region);
    }

    private static T ReadExternalDevice<T>(uint address) where T : unmanaged
    {
        Trace.TraceInformation(ExceptionText.Get(CoreErrorResourceKeys.MemoryExternalRead, address));
        return default;
    }

    private static void WriteExternalDevice<T>(uint address, T data) where T : unmanaged, IBinaryInteger<T>
    {
        Trace.TraceInformation(ExceptionText.Get(CoreErrorResourceKeys.MemoryExternalWrite, address, uint.CreateTruncating(data)));
    }

    private int _area5Handler;

    private void InitializeArea5Map()
    {
        _area5Handler = _sh4.RegisterMemoryHandler(
            ReadExternalDevice<byte>, ReadExternalDevice<ushort>, ReadExternalDevice<uint>,
            WriteExternalDevice<byte>, WriteExternalDevice<ushort>, WriteExternalDevice<uint>);
    }

    private void MapArea5(uint region)
    {
        _sh4.MapMemoryHandler(_area5Handler, region | 0x14, region | 0x17);
    }

}
