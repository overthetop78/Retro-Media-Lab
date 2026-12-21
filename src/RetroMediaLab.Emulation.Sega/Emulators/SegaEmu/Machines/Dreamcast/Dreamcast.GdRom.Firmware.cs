using System.IO;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
public sealed unsafe partial class GdRomFirmware
{
    private readonly GdRom _drive;
    internal GdRomFirmware(GdRom drive) => _drive = drive;
    public const uint DriveBusy = GdRom.GD_BUSY;
    public const uint DrivePaused = GdRom.GD_PAUSE;
    public const uint DriveStandby = GdRom.GD_STANDBY;
    public const uint DrivePlaying = GdRom.GD_PLAY;
    public uint DriveStatus { get => _drive.HleSectorNumber.Status; set => _drive.HleSectorNumber.Status = value; }
    public ref int SenseKey => ref _drive.SenseKey;
    public ref int SenseAsc => ref _drive.SenseAsc;
    public ref int SenseAscq => ref _drive.SenseAscq;
    public AudioState Audio => new(_drive);
    public HardwareInfo Hardware => new(_drive);
    public uint GetSubcode(uint format, uint fad, byte* subcode) => _drive.GetSubcode(format, fad, subcode);
    public void Serialize(BinaryWriter writer) => _drive.Serialize(writer);
    public void Deserialize(BinaryReader reader, int version) => _drive.Deserialize(reader, version);
    public enum AudioStatus
    {
        NoInfo = (int)GdRom.CddaStatus.NoInfo,
        Playing = (int)GdRom.CddaStatus.Playing,
        Paused = (int)GdRom.CddaStatus.Paused,
        Terminated = (int)GdRom.CddaStatus.Terminated,
    }
    public readonly struct AudioState
    {
        private readonly GdRom _drive;
        internal AudioState(GdRom drive) => _drive = drive;
        public AudioStatus Status { get => (AudioStatus)_drive.HleCdda.Status; set => _drive.HleCdda.Status = (GdRom.CddaStatus)value; }
        public ref uint Repeats => ref _drive.HleCdda.Repeats;
        public ref uint StartFad => ref _drive.HleCdda.StartAddress.Fad;
        public ref uint EndFad => ref _drive.HleCdda.EndAddress.Fad;
        public ref uint CurrentFad => ref _drive.HleCdda.CurrentAddress.Fad;
    }
    public readonly struct HardwareInfo
    {
        private readonly GdRom _drive;
        internal HardwareInfo(GdRom drive) => _drive = drive;
        public ref byte Speed => ref _drive.HleHardware.Speed;
        public ref byte StandbyHigh => ref _drive.HleHardware.StandbyHigh;
        public ref byte StandbyLow => ref _drive.HleHardware.StandbyLow;
        public const byte ReadFlagsMask = GdRom.ReadFlagsMask;
        public ref byte ReadFlags => ref _drive.HleHardware.ReadFlags;
        public ref byte ReadRetry => ref _drive.HleHardware.ReadRetry;
    }
}