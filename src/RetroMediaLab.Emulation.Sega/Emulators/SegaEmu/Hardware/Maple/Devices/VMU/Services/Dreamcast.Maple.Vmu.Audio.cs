using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal partial class DreamcastMapleVmu
{
    private const int SaveVersion22 = 817;
    private const int SaveVersion49 = 844;
    private static readonly int[] ToneAttenuation = CreateToneAttenuation();
    private static int[] CreateToneAttenuation()
    {
        var values = new int[256 + 768];
        for (int i = 0; i < 256; i++)
            values[i] = (int)((1 << 15) / Math.Pow(2.0, i / 16.0));
        return values;
    }
    private struct Fp22_10
    {
        internal uint Full;
        internal uint Fp => Full & 0x3ff;
        internal uint Ip { readonly get => Full >> 10; set => Full = (Full & 0x3ff) | (value << 10); }
    }
    private static int FPMul(int a, int b, int bits) => (a * b) >> bits;

    internal sealed class VmuBeeper
    {
        private bool _active;
        private int _attenuation = 256;
        private Fp22_10 _waveIndex;
        private int _waveStep;

        private static readonly int[] Wave =
        [
            503, -3519,
            -7540, -8214, -8209, -8214, -8209, -5199, -1172,  2843,
            6873,  8207,  8214,  8209,  8212,  5866,  1840, -2175,
            -6203, -8210, -8215, -8209, -8214, -6533, -2516,  1507,
            5526,  8212,  8210,  8212,  8210,  7206,  3187,  -841,
            -4856, -8215, -8209, -8214, -8208, -7882, -3850,   162,
            4187,  8213,  8208,  8213,  8209,  8211,  4525
        ];

        internal void Init()
        {
            _active = false;
            _attenuation = 256;
            _waveIndex.Full = 0;
            _waveStep = 0;
        }

        internal void Update(int period, int on)
        {
            if (on == 0 || period == 0 || on >= period)
            {
                _active = false;
            }
            else
            {
                _active = true;
                int frequency = 6000000 / 6 / period;
                _waveStep = frequency * 1024 / 2698;
            }
        }

        internal int GetSample()
        {
            if (!_active && _attenuation >= 256)
                return 0;

            _waveIndex.Full += unchecked((uint)_waveStep);
            _waveIndex.Ip %= (uint)Wave.Length;
            uint nextIndex = (_waveIndex.Ip + 1) % (uint)Wave.Length;
            int sample = (FPMul(Wave[_waveIndex.Ip], (int)(1024 - _waveIndex.Fp), 10)
                + FPMul(Wave[nextIndex], (int)_waveIndex.Fp, 10)) * 2;
            sample = FPMul(sample, ToneAttenuation[_attenuation], 15);
            if (_active)
                _attenuation = Math.Max(_attenuation - 2, 0);
            else
                _attenuation = Math.Min(_attenuation + 2, 256);
            return sample;
        }

        internal void Serialize(BinaryWriter writer)
        {
            writer.Write(_active);
            writer.Write(_attenuation);
            writer.Write(_waveIndex.Full);
            writer.Write(_waveStep);
        }

        internal void Deserialize(BinaryReader reader, int version)
        {
            if (version < SaveVersion49)
            {
                if (version >= SaveVersion22)
                {
                    reader.ReadInt32();
                    reader.ReadInt32();
                    reader.ReadInt32();
                }
                Init();
            }
            else
            {
                _active = reader.ReadBoolean();
                _attenuation = reader.ReadInt32();
                _waveIndex.Full = reader.ReadUInt32();
                _waveStep = reader.ReadInt32();
            }
        }
    }

    private const int IndependentToneStateVersion = 861;
    private readonly VmuBeeper _beep = new();
    private void SetTone(int on, int period) => Machine.Audio.Update(this, on, period);
    internal void UpdateToneState(int on, int period) => _beep.Update(period, on);
    internal void ResetToneState() => _beep.Init();
    internal int ReadToneState() => _beep.GetSample();
    internal void SerializeToneState(BinaryWriter writer) => _beep.Serialize(writer);
    internal void DeserializeToneState(BinaryReader reader, int version)
    {
        if (version >= IndependentToneStateVersion) _beep.Deserialize(reader, version);
        else _beep.Init();
    }
}