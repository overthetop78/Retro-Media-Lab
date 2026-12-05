using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class AicaSoundGenerator
{
    internal static void ReadCommonReg(uint register, bool isByte)
    {
        AicaCommonData* common = AicaMemory.CommonData;
        switch (register)
        {
            case 0x2808:
            case 0x2809:
                // Flags describe occupancy before the data byte is consumed.
                // Overflow retention/acknowledgement needs hardware confirmation.
                common->MIFUL = Aica.MidiSendBuffer.Count >= Aica.MidiInputFifoCapacity ? 1u : 0u;
                if (Aica.MidiSendBuffer.Count != 0)
                {
                    if (!isByte || register == 0x2808)
                    {
                        common->MIBUF = Aica.MidiSendBuffer.Dequeue();
                    }
                    common->MIEMP = 0;
                }
                else
                {
                    common->MIEMP = 1;
                }
                common->MOEMP = 1;
                common->MOFUL = 0;
                break;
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
