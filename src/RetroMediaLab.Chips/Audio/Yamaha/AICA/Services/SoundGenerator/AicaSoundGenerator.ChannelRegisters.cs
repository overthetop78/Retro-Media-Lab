using System.Diagnostics;
using System.Runtime.InteropServices;
#if CLIP_WARN
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
#endif

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class AicaSoundGenerator
{
    private sealed partial class Channel
    {
        internal void RegWrite(uint offset, int size)
        {
            switch (offset)
            {
                case 0x00:
                case 0x01:
                    UpdateStreamStep();
                    UpdatePitch();
                    if (offset == 0 || size == 2)
                        UpdateSa();
                    if ((offset == 1 || size == 2) && Ccd->KYONEX != 0)
                    {
                        Ccd->KYONEX = 0;
                        foreach (Channel channel in Channels)
                        {
                            if (channel.Ccd->KYONB != 0)
                                channel.KeyOn();
                            else
                                channel.KeyOff();
                        }
                    }
                    break;

                case 0x04:
                case 0x05:
                    UpdateSa();
                    break;

                case 0x08:
                case 0x09:
                case 0x0C:
                case 0x0D:
                    UpdateLoop();
                    break;

                case 0x10:
                case 0x11:
                    UpdateAeg();
                    break;

                case 0x14:
                case 0x15:
                    UpdateStreamStep();
                    UpdateAeg();
                    break;

                case 0x18:
                case 0x19:
                    UpdatePitch();
                    UpdateAeg();
                    UpdateFeg();
                    break;

                case 0x1C:
                case 0x1D:
                    UpdateLfo(false);
                    break;

                case 0x20:
                    UpdateDspMix();
                    UpdateAttenuations();
                    break;

                case 0x24:
                case 0x25:
                    UpdateAttenuations();
                    break;

                case 0x28:
                case 0x29:
                    if (size == 2 || offset == 0x28)
                        UpdateFeg();
                    UpdateAttenuations();
                    break;

                case 0x2C:
                case 0x2D:
                case 0x30:
                case 0x31:
                case 0x34:
                case 0x35:
                case 0x38:
                case 0x39:
                case 0x3C:
                case 0x3D:
                case 0x40:
                case 0x41:
                case 0x44:
                case 0x45:
                    UpdateFeg();
                    break;
            }
        }

        private void UpdateSa()
        {
            Sa = (Ccd->SA_hi << 16) | Ccd->SA_low;
            if (Ccd->PCMS == (uint)PcmType.Pcm16)
                Sa &= ~1u;
        }

        internal void UpdateLoop()
        {
            Loop.Lsa = Ccd->LSA;
            Loop.Lea = Ccd->LEA;
            Loop.AlignedLea = (Loop.Lea + 3) & ~3u;
        }
    }

}
