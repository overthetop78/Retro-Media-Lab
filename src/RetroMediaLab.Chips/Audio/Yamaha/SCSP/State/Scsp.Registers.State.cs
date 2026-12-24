namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private readonly byte[] _registerRam = new byte[RegisterRamSize];
    private uint _mem4b;
    private int _masterVolume;
    private int _ringLength;
    private int _ringBase;
    private int _monitorSlot;
    private int _callAddress;
    private int _mainInterruptEnable;
    private int _mainInterruptPending;
    private int _soundInterruptEnable;
    private int _soundInterruptPending;
    private int _soundInterruptLevel0;
    private int _soundInterruptLevel1;
    private int _soundInterruptLevel2;
    private int _envelopePhase;
    private int _envelopeLevel;

}
