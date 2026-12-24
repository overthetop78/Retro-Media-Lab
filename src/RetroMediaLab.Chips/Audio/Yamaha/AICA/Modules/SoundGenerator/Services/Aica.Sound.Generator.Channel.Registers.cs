namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    private sealed partial class Channel
    {
        internal void RegWrite(uint offset, int size)
        {
            switch (offset)
            {
                case ChannelControlAddress:
                case ChannelControlAddress + 1:
                    UpdateStreamStep();
                    UpdatePitch();
                    if (offset == ChannelControlAddress || size == sizeof(ushort))
                        UpdateSa();
                    if ((offset == ChannelControlAddress + 1 || size == sizeof(ushort)) && Ccd->KYONEX != 0)
                    {
                        Ccd->KYONEX = 0;
                        foreach (Channel channel in _owner.Channels)
                        {
                            if (channel.Ccd->KYONB != 0)
                                channel.KeyOn();
                            else
                                channel.KeyOff();
                        }
                    }
                    break;

                case SampleAddressLowAddress:
                case SampleAddressLowAddress + 1:
                    UpdateSa();
                    break;

                case LoopStartAddress:
                case LoopStartAddress + 1:
                case LoopEndAddress:
                case LoopEndAddress + 1:
                    UpdateLoop();
                    break;

                case AmplitudeAttackDecayAddress:
                case AmplitudeAttackDecayAddress + 1:
                    UpdateAeg();
                    break;

                case AmplitudeReleaseAddress:
                case AmplitudeReleaseAddress + 1:
                    UpdateStreamStep();
                    UpdateAeg();
                    break;

                case PitchAddress:
                case PitchAddress + 1:
                    UpdatePitch();
                    UpdateAeg();
                    UpdateFeg();
                    break;

                case LfoControlAddress:
                case LfoControlAddress + 1:
                    UpdateLfo(false);
                    break;

                case DspSendAddress:
                    UpdateDspMix();
                    UpdateAttenuations();
                    break;

                case DirectSendAddress:
                case DirectSendAddress + 1:
                    UpdateAttenuations();
                    break;

                case FilterControlAddress:
                case FilterControlAddress + 1:
                    if (size == sizeof(ushort) || offset == FilterControlAddress)
                        UpdateFeg();
                    UpdateAttenuations();
                    break;

                case FilterLevel0Address:
                case FilterLevel0Address + 1:
                case FilterLevel1Address:
                case FilterLevel1Address + 1:
                case FilterLevel2Address:
                case FilterLevel2Address + 1:
                case FilterLevel3Address:
                case FilterLevel3Address + 1:
                case FilterLevel4Address:
                case FilterLevel4Address + 1:
                case FilterAttackDecay1Address:
                case FilterAttackDecay1Address + 1:
                case FilterDecay2ReleaseAddress:
                case FilterDecay2ReleaseAddress + 1:
                    UpdateFeg();
                    break;
            }
        }

        private void UpdateSa()
        {
            Sa = (Ccd->SA_hi << 16) | Ccd->SA_low;
            if (Ccd->PCMS == (uint)SampleFormat.Pcm16)
                Sa &= ~1u;
        }

        internal void UpdateLoop()
        {
            Loop.Lsa = Ccd->LSA;
            Loop.Lea = Ccd->LEA;
            Loop.AlignedLea = (Loop.Lea + AdpcmStreamLoopAlignment - 1) & ~(AdpcmStreamLoopAlignment - 1);
        }
    }
}
