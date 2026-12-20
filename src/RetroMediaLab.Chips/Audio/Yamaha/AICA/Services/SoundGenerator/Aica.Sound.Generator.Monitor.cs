namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class AicaSoundGenerator
{
    internal void ReadCommonReg(uint register, bool isByte)
    {
        AicaCommonData* common = _aica.Memory.CommonData;
        switch (register)
        {
            case 0x2808:
            case 0x2809:
            {
                int count = _aica.MidiSendBuffer.Count;
                common->MIFUL = count == Aica.MidiInputFifoCapacity ? 1u : 0u;
                common->MIEMP = count == 0 ? 1u : 0u;

                bool readData = !isByte || register == 0x2808;
                if (readData && count != 0)
                    common->MIBUF = _aica.MidiSendBuffer.Dequeue();

                common->MOEMP = 1;
                common->MOFUL = 0;
                break;
            }
            case 0x2810:
            case 0x2811:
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
                    common->EG = aeg > 0x3bf ? 0x1fff : unchecked((uint)aeg);
                    common->SGC = (uint)channel.Aeg.State;
                }

                if (!isByte || register == 0x2811)
                    channel.Loop.Looped = 0;
                break;
            }
            case 0x2814:
            case 0x2815:
            {
                Channel channel = Channels[common->MSLC];
                common->CA = channel.Ca;
                if (channel.Loop.Lea > channel.Loop.Lsa && channel.Loop.Lea > 3)
                    common->CA = Math.Min(common->CA, channel.Loop.Lea - 3);
                break;
            }
        }
    }
}
