namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    internal void ReadChannelMonitor(uint register, bool isByte)
    {
        AicaCommonData* common = _aica.Memory.CommonData;
        switch (register)
        {
            case EnvelopeMonitorAddress:
            case EnvelopeMonitorAddress + 1:
            {
                Channel channel = Channels[common->MSLC];

                common->LP = channel.Loop.Looped;
                if (common->AFSEL != 0)
                {
                    common->EG = channel.Feg.GetValue();
                    common->SGC = (uint)channel.Feg.State;
                }
                else
                {
                    int aeg = channel.Aeg.GetValue();
                    common->EG = aeg > AegMonitorSaturationThreshold ? EnvelopeMonitorMaximum : unchecked((uint)aeg);
                    common->SGC = (uint)channel.Aeg.State;
                }

                if (!isByte || register == EnvelopeMonitorAddress + 1)
                    channel.Loop.Looped = 0;
                break;
            }
            case PositionMonitorAddress:
            case PositionMonitorAddress + 1:
            {
                Channel channel = Channels[common->MSLC];
                common->CA = channel.Ca;
                if (channel.Loop.Lea > channel.Loop.Lsa && channel.Loop.Lea > PositionMonitorLeadSamples)
                    common->CA = Math.Min(common->CA, channel.Loop.Lea - PositionMonitorLeadSamples);
                break;
            }
        }
    }
}
