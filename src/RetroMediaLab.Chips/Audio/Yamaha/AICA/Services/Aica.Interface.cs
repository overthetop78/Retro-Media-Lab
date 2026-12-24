namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class AicaInterface
{
    internal AicaInterface(Aica aica) => _aica = aica;

    public Action<bool>? MainInterruptChanged
    {
        get => _aica.MainInterruptChanged;
        set => _aica.MainInterruptChanged = value;
    }

    public void SynchronizeMainInterrupt() => _aica.ResynchronizeMainInterrupt();

    public byte* Ram
    {
        get
        {
            fixed (byte* ram = &RamRegion[0])
                return ram;
        }
    }

    internal void TimeStep() => _aica.TimeStep();

    internal void ConfigureRam(uint size, uint mask)
    {
        if (size != 0 && (size < sizeof(uint) || size > AramSizeMax || (size & (size - 1)) != 0))
            throw new ArgumentOutOfRangeException(nameof(size));
        if (mask != (size == 0 ? 0 : size - 1))
            throw new ArgumentException(null, nameof(mask));
        RamSize = size;
        RamMask = mask;
    }

    internal unsafe void Init()
    {
        if (RamSize == 0 || RamRegion.Size != RamSize || Ram == null)
            throw new InvalidOperationException();
        _aica.Init();
    }
    internal void Reset(bool hard) => _aica.Reset(hard);
    internal void Term() => _aica.Term();

    internal void SetMidiReceiver(Action<byte>? handler) => _aica.Memory.SetMidiReceiver(handler);
    internal void MidiSend(byte data) => _aica.MidiSend(data);
}
