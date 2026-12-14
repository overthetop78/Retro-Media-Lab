using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class Hks0100TouchScreen : Sh4SerialPipe
{
    private bool _button;
    private int _x;
    private int _y;
    private readonly Queue<byte> _buffer = new();

    private void Update()
    {
        var (x, y, button) = MapleMachine.ReadAbsolutePointer(0);
        if (button != _button || x != _x || y != _y)
        {
            _button = button;
            _x = x;
            _y = y;
            _buffer.Enqueue((byte)(0x40 | (_button ? 1 : 0)));
            _buffer.Enqueue((byte)((_x * 3000 / 640) & 0x3f));
            _buffer.Enqueue((byte)(((_x * 3000 / 640) >> 6) & 0x3f));
            _buffer.Enqueue((byte)((_y * 2294 / 480) & 0x3f));
            _buffer.Enqueue((byte)(((_y * 2294 / 480) >> 6) & 0x3f));
            _buffer.Enqueue(0);
            _buffer.Enqueue(0);
        }
    }

    internal void Reset()
    {
        _button = false;
        _x = 0;
        _y = 0;
        _buffer.Clear();
    }

    public override int Available()
    {
        Update();
        return _buffer.Count;
    }

    public override byte Read() => _buffer.TryDequeue(out byte value) ? value : (byte)0;
}
