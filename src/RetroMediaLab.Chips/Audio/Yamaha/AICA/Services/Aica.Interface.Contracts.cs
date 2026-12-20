using System.IO;
using System.Numerics;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed partial class AicaInterface
{
    internal const uint AramSizeMax = 8 * 1024 * 1024;
    internal const uint ArmClock = 45_158_400 / 2;

    internal uint RamSize { get; private set; }
    internal uint RamMask { get; private set; }

    internal void ConfigureRam(uint size, uint mask)
    {
        RamSize = size;
        RamMask = mask;
    }

    internal uint GetRtcNow() => _aica.Rtc.GetRtcNow();
    public T ReadRtcRegister<T>(uint address) where T : unmanaged, IBinaryInteger<T> => _aica.Rtc.ReadRegister<T>(address);
    public void WriteRtcRegister<T>(uint address, T data) where T : unmanaged, IBinaryInteger<T> => _aica.Rtc.WriteRegister(address, data);
    public partial T ReadAicaRegister<T>(uint address) where T : unmanaged, IBinaryInteger<T>;
    public partial void WriteAicaRegister<T>(uint address, T data) where T : unmanaged, IBinaryInteger<T>;

    internal void Init() => _aica.Init();
    internal void Reset(bool hard) => _aica.Reset(hard);
    internal void Term() => _aica.Term();
    internal partial void Serialize(BinaryWriter writer, bool rollback);
    internal partial void Deserialize(BinaryReader reader, int version, bool rollback);

    internal void SetMidiReceiver(Action<byte>? handler) => _aica.Memory.SetMidiReceiver(handler);
    internal void MidiSend(byte data) => _aica.MidiSend(data);
}
