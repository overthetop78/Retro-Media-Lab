namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private const int CH_8139 = 0;
    private const int CH_8139_K = CH_8139 + 1;
    private const int CH_8139A = CH_8139_K + 1;
    private const int CH_8139A_G = CH_8139A + 1;
    private const int CH_8139B = CH_8139A_G + 1;
    private const int CH_8130 = CH_8139B + 1;
    private const int CH_8139C = CH_8130 + 1;
    private const int CH_8100 = CH_8139C + 1;
    private const int CH_8100B_8139D = CH_8100 + 1;
    private const int CH_8101 = CH_8100B_8139D + 1;
    private const int HasHltClk = (1 << 0);
    private const int HasLWake = (1 << 1);
}
