using System.IO;

namespace RetroMediaLab.Chips.Controllers.Sega.GdRom;

public static unsafe class GdRomFirmware
{
    public const uint DriveBusy = GdRomInterface.GD_BUSY;
    public const uint DrivePaused = GdRomInterface.GD_PAUSE;
    public const uint DriveStandby = GdRomInterface.GD_STANDBY;
    public const uint DrivePlaying = GdRomInterface.GD_PLAY;

    public static uint DriveStatus
    {
        get => GdRomInterface.HleSectorNumber.Status;
        set => GdRomInterface.HleSectorNumber.Status = value;
    }

    public static ref int SenseKey => ref GdRomInterface.SenseKey;
    public static ref int SenseAsc => ref GdRomInterface.SenseAsc;
    public static ref int SenseAscq => ref GdRomInterface.SenseAscq;

    public static AudioState Audio => default;
    public static HardwareInfo Hardware => default;

    public static uint GetSubcode(uint format, uint fad, byte* subcode) => GdRomInterface.GetSubcode(format, fad, subcode);
    public static void Serialize(BinaryWriter writer) => GdRomInterface.Serialize(writer);
    public static void Deserialize(BinaryReader reader, int version) => GdRomInterface.Deserialize(reader, version);

    public enum AudioStatus
    {
        NoInfo = (int)GdRomInterface.CddaStatus.NoInfo,
        Playing = (int)GdRomInterface.CddaStatus.Playing,
        Paused = (int)GdRomInterface.CddaStatus.Paused,
        Terminated = (int)GdRomInterface.CddaStatus.Terminated,
    }

    public readonly struct AudioState
    {
        public AudioStatus Status
        {
            get => (AudioStatus)GdRomInterface.HleCdda.Status;
            set => GdRomInterface.HleCdda.Status = (GdRomInterface.CddaStatus)value;
        }

        public ref uint Repeats => ref GdRomInterface.HleCdda.Repeats;
        public ref uint StartFad => ref GdRomInterface.HleCdda.StartAddress.Fad;
        public ref uint EndFad => ref GdRomInterface.HleCdda.EndAddress.Fad;
        public ref uint CurrentFad => ref GdRomInterface.HleCdda.CurrentAddress.Fad;
    }

    public readonly struct HardwareInfo
    {
        public ref byte Speed => ref GdRomInterface.HleHardware.Speed;
        public ref byte StandbyHigh => ref GdRomInterface.HleHardware.StandbyHigh;
        public ref byte StandbyLow => ref GdRomInterface.HleHardware.StandbyLow;
        public const byte ReadFlagsMask = 0x39;
        public ref byte ReadFlags => ref GdRomInterface.HleHardware.ReadFlags;
        public ref byte ReadRetry => ref GdRomInterface.HleHardware.ReadRetry;
    }
}
