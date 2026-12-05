using System.Numerics;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Accurate
    {
        private const byte Attack = 0, Decay1 = 1, Decay2 = 2, Release = 3;
        private sealed class Slot
        {
            public uint StartAddr;
            public ushort LoopStart, LoopEnd;
            public bool KeyBit, WF8Bit;
            public byte LoopMode, SourceControl;
            public ushort SBXOR;
            public readonly byte[] EnvRates = new byte[4];
            public bool AttackHold, AttackLoopLink;
            public byte DecayLevel, KRS, TotalLevel;
            public bool EGBypass, SoundDirect, StackWriteInhibit;
            public byte ModLevel, ModInputX, ModInputY, Octave;
            public ushort FreqNum;
            public byte ALFOModLevel, ALFOWaveform, PLFOModLevel, PLFOWaveform, LFOFreq;
            public bool LFOReset;
            public readonly short[] DirectVolume = new short[2];
            public readonly short[] EffectVolume = new short[2];
            public uint ShortWaveMask;
            public bool ShortWave;
            public ushort CurrentAddr;
            public uint PhaseWhacker;
            public bool InLoop, LoopSub, WFAllowAccess;
            public byte EnvPhase;
            public uint EnvLevel;
            public byte ToDSPSelect, ToDSPLevel;
            public byte LFOCounter;
            public ushort LFOTimeCounter;
        }

        private readonly Memory<byte> _ram;
        private readonly Scsp.Dsp _dsp;
        private readonly Slot[] _slots = new Slot[32];
        private readonly ushort[,] _slotRegisters = new ushort[32, 16];
        private readonly ushort[] _soundStack = new ushort[64];
        private readonly ushort[] _soundStackDelayer = new ushort[4];
        private bool _keyExecute;
        private uint _lfsr, _globalCounter;
        private ushort _masterVolume, _monitorData;
        private int _mvol;
        internal bool Dac18Bit { get; set; }
        internal int MasterVolumeRegister => _mvol;
        internal ushort MonitorData => _monitorData;

        internal Accurate(Memory<byte> ram, Scsp.Dsp dsp)
        {
            _ram = ram;
            _dsp = dsp;
            Reset();
        }

        internal void Reset()
        {
            Array.Clear(_slotRegisters);
            for (int i = 0; i < 32; i++)
            {
                _slots[i] = new Slot { EnvLevel = 0x3FF, EnvPhase = Release, LFOTimeCounter = 1 };
                RecalcShortWaveMask(_slots[i]);
            }
            Array.Clear(_soundStack);
            Array.Clear(_soundStackDelayer);
            _keyExecute = false;
            _lfsr = 1;
            _globalCounter = 0;
            _mvol = 0;
            _masterVolume = _monitorData = 0;
            Dac18Bit = false;
        }

        private static void RecalcShortWaveMask(Slot slot)
        {
            uint level = (uint)(slot.LoopEnd & 0x780);
            slot.ShortWaveMask = uint.MaxValue;
            if (slot.ShortWave && level != 0)
                slot.ShortWaveMask = (1u << BitOperations.TrailingZeroCount(level)) - 1;
        }

        internal void SetMasterVolume(int value)
        {
            _mvol = value & 15;
            uint volume = 2u << (_mvol >> 1);
            if ((_mvol & 1) == 0) volume -= volume >> 2;
            if (_mvol == 0) volume = 0;
            _masterVolume = (ushort)volume;
        }

        // Mednafen's upper half is a zero-filled dummy allocation, not physical RAM.
        private byte ReadByte(uint address)
        {
            uint index = address ^ 1u;
            return index < _ram.Length ? _ram.Span[(int)index] : (byte)0;
        }

        private ushort ReadWord(uint index)
        {
            Span<ushort> words = MemoryMarshal.Cast<byte, ushort>(_ram.Span);
            return index < words.Length ? words[(int)index] : (ushort)0;
        }
    }
}
