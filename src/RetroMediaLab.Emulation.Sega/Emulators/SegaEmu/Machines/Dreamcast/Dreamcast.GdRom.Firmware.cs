using System.IO;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
public static unsafe partial class GdRomFirmware
{
    public const uint DriveBusy = GdRom.GD_BUSY;
    public const uint DrivePaused = GdRom.GD_PAUSE;
    public const uint DriveStandby = GdRom.GD_STANDBY;
    public const uint DrivePlaying = GdRom.GD_PLAY;
    public static uint DriveStatus { get => GdRom.HleSectorNumber.Status; set => GdRom.HleSectorNumber.Status = value; }
    public static ref int SenseKey => ref GdRom.SenseKey;
    public static ref int SenseAsc => ref GdRom.SenseAsc;
    public static ref int SenseAscq => ref GdRom.SenseAscq;
    public static AudioState Audio => default;
    public static HardwareInfo Hardware => default;

    public static uint GetSubcode(uint format, uint fad, byte* subcode) => GdRom.GetSubcode(format, fad, subcode);
    public static void Serialize(BinaryWriter writer) => GdRom.Serialize(writer);
    public static void Deserialize(BinaryReader reader, int version) => GdRom.Deserialize(reader, version);
    public enum AudioStatus
    {
        NoInfo = (int)GdRom.CddaStatus.NoInfo,
        Playing = (int)GdRom.CddaStatus.Playing,
        Paused = (int)GdRom.CddaStatus.Paused,
        Terminated = (int)GdRom.CddaStatus.Terminated,
    }

    public readonly struct AudioState
    {
        public AudioStatus Status { get => (AudioStatus)GdRom.HleCdda.Status; set => GdRom.HleCdda.Status = (GdRom.CddaStatus)value; }
        public ref uint Repeats => ref GdRom.HleCdda.Repeats;
        public ref uint StartFad => ref GdRom.HleCdda.StartAddress.Fad;
        public ref uint EndFad => ref GdRom.HleCdda.EndAddress.Fad;
        public ref uint CurrentFad => ref GdRom.HleCdda.CurrentAddress.Fad;
    }

    public readonly struct HardwareInfo
    {
        public ref byte Speed => ref GdRom.HleHardware.Speed;
        public ref byte StandbyHigh => ref GdRom.HleHardware.StandbyHigh;
        public ref byte StandbyLow => ref GdRom.HleHardware.StandbyLow;

        public const byte ReadFlagsMask = GdRom.ReadFlagsMask;
        public ref byte ReadFlags => ref GdRom.HleHardware.ReadFlags;
        public ref byte ReadRetry => ref GdRom.HleHardware.ReadRetry;
    }
}
