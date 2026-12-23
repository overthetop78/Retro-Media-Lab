using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed class MapleVmuAudio
{
    private readonly object Gate = new();
    private readonly List<DreamcastMapleVmu> _devices = [];
    internal bool SoundEnabled { get; set; }
    internal void Attach(DreamcastMapleVmu device)
    {
        lock (Gate) _devices.Add(device);
    }
    internal void Detach(DreamcastMapleVmu device)
    {
        lock (Gate) _devices.Remove(device);
    }
    internal void Update(DreamcastMapleVmu device, int on, int period)
    {
        lock (Gate)
        {
            device.UpdateToneState(on, period);
        }
    }
    internal int ReadToneSample()
    {
        if (!SoundEnabled) return 0;
        lock (Gate)
        {
            int sample = 0;
            foreach (DreamcastMapleVmu device in _devices) sample += device.ReadToneState();
            return Math.Clamp(sample, short.MinValue, short.MaxValue);
        }
    }
    internal void ResetTone()
    {
        lock (Gate)
        {
            foreach (DreamcastMapleVmu device in _devices) device.ResetToneState();
        }
    }
    internal void Serialize(DreamcastMapleVmu device, BinaryWriter writer)
    {
        lock (Gate) device.SerializeToneState(writer);
    }
    internal void Deserialize(DreamcastMapleVmu device, BinaryReader reader)
    {
        lock (Gate) device.DeserializeToneState(reader);
    }
}
