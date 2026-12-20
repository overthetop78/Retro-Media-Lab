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
        _area1Video32 = Sh4Machine.RegisterMemoryHandler(
            _holly.ReadVideoMemory<byte>, _holly.ReadVideoMemory<ushort>, _holly.ReadVideoMemory<uint>,
            (address, value) => _holly.WriteVideoMemory(address, value),
            (address, value) => _holly.WriteVideoMemory(address, value),
            (address, value) => _holly.WriteVideoMemory(address, value));
    }

    private void MapArea1(uint region)
    {
        Sh4Machine.MapMemoryBlock((nuint)HollyChip.VideoRamPointer, 0x04 | region, 0x04 | region, HollyChip.VideoRamMask);
        Sh4Machine.MapMemoryHandler(_area1Video32, 0x05 | region, 0x05 | region);
        Sh4Machine.MirrorMemoryMapping(0x06 | region, 0x04 | region, 0x02);
    }

    private static void InitializeArea3Map()
    {
    }

    private unsafe void MapArea3(uint region)
    {
        Sh4Machine.MapMemoryBlockMirror((nuint)Unsafe.AsPointer(ref Sh4Machine.MainRamRegion[0]), 0x0C | region, 0x0F | region, Sh4Machine.Platform.RamSize);
    }

    private int _area4Lower;
    private int _area4Upper;

    private void InitializeArea4Map()
    {
        _area4Lower = Sh4Machine.RegisterMemoryHandler(
            address => _holly.ReadGraphicsStream<byte>(address, false),
            address => _holly.ReadGraphicsStream<ushort>(address, false),
            address => _holly.ReadGraphicsStream<uint>(address, false),
            (address, data) => _holly.WriteGraphicsStream<byte>(address, data, false),
            (address, data) => _holly.WriteGraphicsStream<ushort>(address, data, false),
            (address, data) => _holly.WriteGraphicsStream<uint>(address, data, false));
        _area4Upper = Sh4Machine.RegisterMemoryHandler(
            address => _holly.ReadGraphicsStream<byte>(address, true),
            address => _holly.ReadGraphicsStream<ushort>(address, true),
            address => _holly.ReadGraphicsStream<uint>(address, true),
            (address, data) => _holly.WriteGraphicsStream<byte>(address, data, true),
            (address, data) => _holly.WriteGraphicsStream<ushort>(address, data, true),
            (address, data) => _holly.WriteGraphicsStream<uint>(address, data, true));
    }

    private void MapArea4(uint region)
    {
        Sh4Machine.MapMemoryHandler(_area4Lower, 0x11 | region, 0x11 | region);
        Sh4Machine.MapMemoryHandler(_area4Upper, 0x13 | region, 0x13 | region);
    }

    private static T ReadExternalDevice<T>(uint address) where T : unmanaged
    {
        Trace.TraceInformation($"Read ext. device (Area 5) undefined @ {address:x8}");
        return default;
    }

    private static void WriteExternalDevice<T>(uint address, T data) where T : unmanaged, IBinaryInteger<T>
    {
        Trace.TraceInformation($"Write ext. device (Area 5) undefined @ {address:x8}: {uint.CreateTruncating(data):x}");
    }

    private int _area5Handler;

    private void InitializeArea5Map()
    {
        _area5Handler = Sh4Machine.RegisterMemoryHandler(
            ReadExternalDevice<byte>, ReadExternalDevice<ushort>, ReadExternalDevice<uint>,
            WriteExternalDevice<byte>, WriteExternalDevice<ushort>, WriteExternalDevice<uint>);
    }

    private void MapArea5(uint region)
    {
        Sh4Machine.MapMemoryHandler(_area5Handler, region | 0x14, region | 0x17);
    }

private static void MapArea6(uint region)
    {
    }

}
