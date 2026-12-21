using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed class MapleVmuAudio
{
    private readonly object Gate = new();
    private readonly List<DreamcastMapleVmu> _devices = [];
    private readonly DreamcastMapleVmu.VmuBeeper _legacyTone = new();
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
            _legacyTone.Init();
            device.UpdateToneState(on, period);
        }
    }
    internal int ReadToneSample()
    {
        if (!SoundEnabled) return 0;
        lock (Gate)
        {
            int sample = _legacyTone.GetSample();
            foreach (DreamcastMapleVmu device in _devices) sample += device.ReadToneState();
            return Math.Clamp(sample, short.MinValue, short.MaxValue);
        }
    }
    internal void ResetTone()
    {
        lock (Gate)
        {
            _legacyTone.Init();
            foreach (DreamcastMapleVmu device in _devices) device.ResetToneState();
        }
    }
    internal void SerializeLegacyTone(BinaryWriter writer)
    {
        lock (Gate) _legacyTone.Serialize(writer);
    }
    internal void DeserializeLegacyTone(BinaryReader reader, int version)
    {
        lock (Gate) _legacyTone.Deserialize(reader, version);
    }
    internal void Serialize(DreamcastMapleVmu device, BinaryWriter writer)
    {
        lock (Gate) device.SerializeToneState(writer);
    }
    internal void Deserialize(DreamcastMapleVmu device, BinaryReader reader, int version)
    {
        lock (Gate) device.DeserializeToneState(reader, version);
    }
}