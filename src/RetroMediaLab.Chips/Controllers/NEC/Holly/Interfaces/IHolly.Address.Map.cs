namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

public interface IHollyAddressMap
{
    int RegisterHandler(Func<uint, byte>? readByte, Func<uint, ushort>? readWord,
        Func<uint, uint>? readLong, Action<uint, byte>? writeByte,
        Action<uint, ushort>? writeWord, Action<uint, uint>? writeLong);
    void MapHandler(int handler, uint start, uint end);
    void MapBlock(nuint address, uint start, uint end, uint mask);
    void MapBlockMirror(nuint address, uint start, uint end, uint length);
    void MirrorMapping(uint destination, uint source, uint count);
}
