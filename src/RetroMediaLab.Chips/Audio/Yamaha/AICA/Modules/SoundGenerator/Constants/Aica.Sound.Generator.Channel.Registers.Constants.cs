namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    private const uint ChannelControlAddress = 0x00;
    private const uint SampleAddressLowAddress = 0x04;
    private const uint LoopStartAddress = 0x08;
    private const uint LoopEndAddress = 0x0C;
    private const uint AmplitudeAttackDecayAddress = 0x10;
    private const uint AmplitudeReleaseAddress = 0x14;
    private const uint PitchAddress = 0x18;
    private const uint LfoControlAddress = 0x1C;
    private const uint DspSendAddress = 0x20;
    private const uint DirectSendAddress = 0x24;
    private const uint FilterControlAddress = 0x28;
    private const uint FilterLevel0Address = 0x2C;
    private const uint FilterLevel1Address = 0x30;
    private const uint FilterLevel2Address = 0x34;
    private const uint FilterLevel3Address = 0x38;
    private const uint FilterLevel4Address = 0x3C;
    private const uint FilterAttackDecay1Address = 0x40;
    private const uint FilterDecay2ReleaseAddress = 0x44;
}
