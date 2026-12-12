namespace RetroMediaLab.Chips.IO.Yamaha.YM6046;

public interface IYm6046Port
{
    Func<byte> Read { get; }
    Action<byte, byte> Write { get; }
}
