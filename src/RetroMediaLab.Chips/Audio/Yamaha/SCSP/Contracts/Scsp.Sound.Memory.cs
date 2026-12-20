namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public readonly record struct ScspSoundMemory(Memory<byte> Ram, uint FetchMask, uint DataMask);
