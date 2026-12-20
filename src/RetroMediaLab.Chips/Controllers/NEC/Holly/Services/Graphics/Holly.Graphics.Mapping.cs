using RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public sealed partial class Holly
{
    private GeometryMapPort? _geometryMapPort;

    public void InitializeGeometryMemoryMap(IHollyAddressMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        var port = new GeometryMapPort(map);
        _graphicsModule.Geometry.ForPlatform?.InitializeMemoryMap(port);
        _geometryMapPort = port;
    }

    public void MapGeometryMemory(uint region)
    {
        if (_graphicsModule.Geometry.ForPlatform is { } geometry)
            geometry.MapMemory(_geometryMapPort ?? throw new InvalidOperationException(
                HollyGraphicsConstants.GeometryMappingMissing), region);
    }

    private sealed class GeometryMapPort(IHollyAddressMap machine) : IHollyAddressMap
    {
        public int RegisterHandler(Func<uint, byte>? readByte, Func<uint, ushort>? readWord,
            Func<uint, uint>? readLong, Action<uint, byte>? writeByte,
            Action<uint, ushort>? writeWord, Action<uint, uint>? writeLong) =>
            machine.RegisterHandler(readByte, readWord, readLong, writeByte, writeWord, writeLong);
        public void MapHandler(int handler, uint start, uint end) => machine.MapHandler(handler, start, end);
        public void MapBlock(nuint address, uint start, uint end, uint mask) => machine.MapBlock(address, start, end, mask);
        public void MapBlockMirror(nuint address, uint start, uint end, uint length) => machine.MapBlockMirror(address, start, end, length);
        public void MirrorMapping(uint destination, uint source, uint count) => machine.MirrorMapping(destination, source, count);
    }
}
