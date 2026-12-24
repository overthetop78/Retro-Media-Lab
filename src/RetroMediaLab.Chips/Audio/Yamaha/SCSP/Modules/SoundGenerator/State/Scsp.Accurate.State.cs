namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Accurate
    {
        internal bool Dac18Bit { get; set; }
        private readonly Memory<byte> _ram;
        private readonly Scsp.Dsp _dsp;
        private readonly ushort[,] _slotRegisters = new ushort[SoundSlotCount, SlotRegisterCount];
        private readonly ushort[] _soundStack = new ushort[SoundStackCount];
        private readonly ushort[] _soundStackDelayer = new ushort[SoundStackDelayCount];
        private bool _keyExecute;
        private uint _lfsr, _globalCounter;
        private ushort _masterVolume, _monitorData;
        private int _mvol;
    }
}
