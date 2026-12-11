namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private static readonly Lazy<OpcodeHandler[]> JumpTable = new(CreateJumpTable);

    private static OpcodeHandler[] CreateJumpTable()
    {
        var table = new OpcodeHandler[0x10000];

        for (int i = 0x0000; i <= 0xFFFF; i += 0x0001)
            table[0x0000 + i] = Op4AFC;
        for (int i = 0x0000; i <= 0x0FFF; i += 0x0001)
            table[0xA000 + i] = OpA000;
        for (int i = 0x0000; i <= 0x0FFF; i += 0x0001)
            table[0xF000 + i] = OpF000;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0000 + i] = Op0000;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0010 + i] = Op0010;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0018 + i] = Op0018;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0020 + i] = Op0020;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0028 + i] = Op0028;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0030 + i] = Op0030;
        table[0x0038] = Op0038;
        table[0x0039] = Op0039;
        table[0x001F] = Op001F;
        table[0x0027] = Op0027;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0040 + i] = Op0040;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0050 + i] = Op0050;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0058 + i] = Op0058;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0060 + i] = Op0060;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0068 + i] = Op0068;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0070 + i] = Op0070;
        table[0x0078] = Op0078;
        table[0x0079] = Op0079;
        table[0x005F] = Op005F;
        table[0x0067] = Op0067;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0080 + i] = Op0080;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0090 + i] = Op0090;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0098 + i] = Op0098;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x00A0 + i] = Op00A0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x00A8 + i] = Op00A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x00B0 + i] = Op00B0;
        table[0x00B8] = Op00B8;
        table[0x00B9] = Op00B9;
        table[0x009F] = Op009F;
        table[0x00A7] = Op00A7;
        table[0x003C] = Op003C;
        table[0x007C] = Op007C;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0200 + i] = Op0200;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0210 + i] = Op0210;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0218 + i] = Op0218;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0220 + i] = Op0220;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0228 + i] = Op0228;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0230 + i] = Op0230;
        table[0x0238] = Op0238;
        table[0x0239] = Op0239;
        table[0x021F] = Op021F;
        table[0x0227] = Op0227;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0240 + i] = Op0240;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0250 + i] = Op0250;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0258 + i] = Op0258;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0260 + i] = Op0260;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0268 + i] = Op0268;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0270 + i] = Op0270;
        table[0x0278] = Op0278;
        table[0x0279] = Op0279;
        table[0x025F] = Op025F;
        table[0x0267] = Op0267;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0280 + i] = Op0280;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0290 + i] = Op0290;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0298 + i] = Op0298;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x02A0 + i] = Op02A0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x02A8 + i] = Op02A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x02B0 + i] = Op02B0;
        table[0x02B8] = Op02B8;
        table[0x02B9] = Op02B9;
        table[0x029F] = Op029F;
        table[0x02A7] = Op02A7;
        table[0x023C] = Op023C;
        table[0x027C] = Op027C;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0A00 + i] = Op0A00;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0A10 + i] = Op0A10;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0A18 + i] = Op0A18;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0A20 + i] = Op0A20;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0A28 + i] = Op0A28;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0A30 + i] = Op0A30;
        table[0x0A38] = Op0A38;
        table[0x0A39] = Op0A39;
        table[0x0A1F] = Op0A1F;
        table[0x0A27] = Op0A27;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0A40 + i] = Op0A40;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0A50 + i] = Op0A50;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0A58 + i] = Op0A58;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0A60 + i] = Op0A60;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0A68 + i] = Op0A68;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0A70 + i] = Op0A70;
        table[0x0A78] = Op0A78;
        table[0x0A79] = Op0A79;
        table[0x0A5F] = Op0A5F;
        table[0x0A67] = Op0A67;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0A80 + i] = Op0A80;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0A90 + i] = Op0A90;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0A98 + i] = Op0A98;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0AA0 + i] = Op0AA0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0AA8 + i] = Op0AA8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0AB0 + i] = Op0AB0;
        table[0x0AB8] = Op0AB8;
        table[0x0AB9] = Op0AB9;
        table[0x0A9F] = Op0A9F;
        table[0x0AA7] = Op0AA7;
        table[0x0A3C] = Op0A3C;
        table[0x0A7C] = Op0A7C;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0400 + i] = Op0400;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0410 + i] = Op0410;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0418 + i] = Op0418;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0420 + i] = Op0420;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0428 + i] = Op0428;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0430 + i] = Op0430;
        table[0x0438] = Op0438;
        table[0x0439] = Op0439;
        table[0x041F] = Op041F;
        table[0x0427] = Op0427;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0440 + i] = Op0440;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0450 + i] = Op0450;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0458 + i] = Op0458;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0460 + i] = Op0460;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0468 + i] = Op0468;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0470 + i] = Op0470;
        table[0x0478] = Op0478;
        table[0x0479] = Op0479;
        table[0x045F] = Op045F;
        table[0x0467] = Op0467;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0480 + i] = Op0480;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0490 + i] = Op0490;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0498 + i] = Op0498;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x04A0 + i] = Op04A0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x04A8 + i] = Op04A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x04B0 + i] = Op04B0;
        table[0x04B8] = Op04B8;
        table[0x04B9] = Op04B9;
        table[0x049F] = Op049F;
        table[0x04A7] = Op04A7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0600 + i] = Op0600;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0610 + i] = Op0610;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0618 + i] = Op0618;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0620 + i] = Op0620;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0628 + i] = Op0628;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0630 + i] = Op0630;
        table[0x0638] = Op0638;
        table[0x0639] = Op0639;
        table[0x061F] = Op061F;
        table[0x0627] = Op0627;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0640 + i] = Op0640;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0650 + i] = Op0650;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0658 + i] = Op0658;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0660 + i] = Op0660;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0668 + i] = Op0668;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0670 + i] = Op0670;
        table[0x0678] = Op0678;
        table[0x0679] = Op0679;
        table[0x065F] = Op065F;
        table[0x0667] = Op0667;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0680 + i] = Op0680;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0690 + i] = Op0690;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0698 + i] = Op0698;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x06A0 + i] = Op06A0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x06A8 + i] = Op06A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x06B0 + i] = Op06B0;
        table[0x06B8] = Op06B8;
        table[0x06B9] = Op06B9;
        table[0x069F] = Op069F;
        table[0x06A7] = Op06A7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0C00 + i] = Op0C00;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0C10 + i] = Op0C10;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0C18 + i] = Op0C18;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0C20 + i] = Op0C20;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0C28 + i] = Op0C28;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0C30 + i] = Op0C30;
        table[0x0C38] = Op0C38;
        table[0x0C39] = Op0C39;
        table[0x0C1F] = Op0C1F;
        table[0x0C27] = Op0C27;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0C40 + i] = Op0C40;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0C50 + i] = Op0C50;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0C58 + i] = Op0C58;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0C60 + i] = Op0C60;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0C68 + i] = Op0C68;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0C70 + i] = Op0C70;
        table[0x0C78] = Op0C78;
        table[0x0C79] = Op0C79;
        table[0x0C5F] = Op0C5F;
        table[0x0C67] = Op0C67;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0C80 + i] = Op0C80;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0C90 + i] = Op0C90;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0C98 + i] = Op0C98;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0CA0 + i] = Op0CA0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0CA8 + i] = Op0CA8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0CB0 + i] = Op0CB0;
        table[0x0CB8] = Op0CB8;
        table[0x0CB9] = Op0CB9;
        table[0x0C9F] = Op0C9F;
        table[0x0CA7] = Op0CA7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0800 + i] = Op0800;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0810 + i] = Op0810;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0818 + i] = Op0818;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0820 + i] = Op0820;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0828 + i] = Op0828;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0830 + i] = Op0830;
        table[0x0838] = Op0838;
        table[0x0839] = Op0839;
        table[0x083A] = Op083A;
        table[0x083B] = Op083B;
        table[0x081F] = Op081F;
        table[0x0827] = Op0827;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0840 + i] = Op0840;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0850 + i] = Op0850;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0858 + i] = Op0858;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0860 + i] = Op0860;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0868 + i] = Op0868;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0870 + i] = Op0870;
        table[0x0878] = Op0878;
        table[0x0879] = Op0879;
        table[0x085F] = Op085F;
        table[0x0867] = Op0867;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0880 + i] = Op0880;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x0890 + i] = Op0890;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x0898 + i] = Op0898;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x08A0 + i] = Op08A0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x08A8 + i] = Op08A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x08B0 + i] = Op08B0;
        table[0x08B8] = Op08B8;
        table[0x08B9] = Op08B9;
        table[0x089F] = Op089F;
        table[0x08A7] = Op08A7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x08C0 + i] = Op08C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x08D0 + i] = Op08D0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x08D8 + i] = Op08D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x08E0 + i] = Op08E0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x08E8 + i] = Op08E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x08F0 + i] = Op08F0;
        table[0x08F8] = Op08F8;
        table[0x08F9] = Op08F9;
        table[0x08DF] = Op08DF;
        table[0x08E7] = Op08E7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x0100 + i + j] = Op0100;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x0110 + i + j] = Op0110;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x0118 + i + j] = Op0118;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x0120 + i + j] = Op0120;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x0128 + i + j] = Op0128;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x0130 + i + j] = Op0130;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x0138 + i] = Op0138;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x0139 + i] = Op0139;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x013A + i] = Op013A;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x013B + i] = Op013B;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x013C + i] = Op013C;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x011F + i] = Op011F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x0127 + i] = Op0127;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x0140 + i + j] = Op0140;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x0150 + i + j] = Op0150;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x0158 + i + j] = Op0158;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x0160 + i + j] = Op0160;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x0168 + i + j] = Op0168;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x0170 + i + j] = Op0170;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x0178 + i] = Op0178;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x0179 + i] = Op0179;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x015F + i] = Op015F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x0167 + i] = Op0167;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x0180 + i + j] = Op0180;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x0190 + i + j] = Op0190;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x0198 + i + j] = Op0198;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x01A0 + i + j] = Op01A0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x01A8 + i + j] = Op01A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x01B0 + i + j] = Op01B0;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x01B8 + i] = Op01B8;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x01B9 + i] = Op01B9;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x019F + i] = Op019F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x01A7 + i] = Op01A7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x01C0 + i + j] = Op01C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x01D0 + i + j] = Op01D0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x01D8 + i + j] = Op01D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x01E0 + i + j] = Op01E0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x01E8 + i + j] = Op01E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x01F0 + i + j] = Op01F0;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x01F8 + i] = Op01F8;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x01F9 + i] = Op01F9;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x01DF + i] = Op01DF;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x01E7 + i] = Op01E7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x0108 + i + j] = Op0108;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x0148 + i + j] = Op0148;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x0188 + i + j] = Op0188;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x01C8 + i + j] = Op01C8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x1000 + i + j] = Op1000;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x1080 + i + j] = Op1080;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x10C0 + i + j] = Op10C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x1100 + i + j] = Op1100;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x1140 + i + j] = Op1140;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x1180 + i + j] = Op1180;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x11C0 + i] = Op11C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x13C0 + i] = Op13C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x1EC0 + i] = Op1EC0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x1F00 + i] = Op1F00;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x1008 + i + j] = Op1008;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x1088 + i + j] = Op1088;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x10C8 + i + j] = Op10C8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x1108 + i + j] = Op1108;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x1148 + i + j] = Op1148;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x1188 + i + j] = Op1188;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x11C8 + i] = Op11C8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x13C8 + i] = Op13C8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x1EC8 + i] = Op1EC8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x1F08 + i] = Op1F08;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x1010 + i + j] = Op1010;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x1090 + i + j] = Op1090;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x10D0 + i + j] = Op10D0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x1110 + i + j] = Op1110;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x1150 + i + j] = Op1150;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x1190 + i + j] = Op1190;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x11D0 + i] = Op11D0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x13D0 + i] = Op13D0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x1ED0 + i] = Op1ED0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x1F10 + i] = Op1F10;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x1018 + i + j] = Op1018;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x1098 + i + j] = Op1098;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x10D8 + i + j] = Op10D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x1118 + i + j] = Op1118;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x1158 + i + j] = Op1158;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x1198 + i + j] = Op1198;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x11D8 + i] = Op11D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x13D8 + i] = Op13D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x1ED8 + i] = Op1ED8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x1F18 + i] = Op1F18;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x1020 + i + j] = Op1020;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x10A0 + i + j] = Op10A0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x10E0 + i + j] = Op10E0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x1120 + i + j] = Op1120;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x1160 + i + j] = Op1160;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x11A0 + i + j] = Op11A0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x11E0 + i] = Op11E0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x13E0 + i] = Op13E0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x1EE0 + i] = Op1EE0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x1F20 + i] = Op1F20;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x1028 + i + j] = Op1028;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x10A8 + i + j] = Op10A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x10E8 + i + j] = Op10E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x1128 + i + j] = Op1128;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x1168 + i + j] = Op1168;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x11A8 + i + j] = Op11A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x11E8 + i] = Op11E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x13E8 + i] = Op13E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x1EE8 + i] = Op1EE8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x1F28 + i] = Op1F28;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x1030 + i + j] = Op1030;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x10B0 + i + j] = Op10B0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x10F0 + i + j] = Op10F0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x1130 + i + j] = Op1130;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x1170 + i + j] = Op1170;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x11B0 + i + j] = Op11B0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x11F0 + i] = Op11F0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x13F0 + i] = Op13F0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x1EF0 + i] = Op1EF0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x1F30 + i] = Op1F30;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x1038 + i] = Op1038;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x10B8 + i] = Op10B8;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x10F8 + i] = Op10F8;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x1138 + i] = Op1138;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x1178 + i] = Op1178;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x11B8 + i] = Op11B8;
        table[0x11F8] = Op11F8;
        table[0x13F8] = Op13F8;
        table[0x1EF8] = Op1EF8;
        table[0x1F38] = Op1F38;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x1039 + i] = Op1039;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x10B9 + i] = Op10B9;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x10F9 + i] = Op10F9;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x1139 + i] = Op1139;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x1179 + i] = Op1179;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x11B9 + i] = Op11B9;
        table[0x11F9] = Op11F9;
        table[0x13F9] = Op13F9;
        table[0x1EF9] = Op1EF9;
        table[0x1F39] = Op1F39;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x103A + i] = Op103A;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x10BA + i] = Op10BA;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x10FA + i] = Op10FA;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x113A + i] = Op113A;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x117A + i] = Op117A;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x11BA + i] = Op11BA;
        table[0x11FA] = Op11FA;
        table[0x13FA] = Op13FA;
        table[0x1EFA] = Op1EFA;
        table[0x1F3A] = Op1F3A;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x103B + i] = Op103B;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x10BB + i] = Op10BB;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x10FB + i] = Op10FB;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x113B + i] = Op113B;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x117B + i] = Op117B;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x11BB + i] = Op11BB;
        table[0x11FB] = Op11FB;
        table[0x13FB] = Op13FB;
        table[0x1EFB] = Op1EFB;
        table[0x1F3B] = Op1F3B;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x103C + i] = Op103C;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x10BC + i] = Op10BC;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x10FC + i] = Op10FC;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x113C + i] = Op113C;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x117C + i] = Op117C;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x11BC + i] = Op11BC;
        table[0x11FC] = Op11FC;
        table[0x13FC] = Op13FC;
        table[0x1EFC] = Op1EFC;
        table[0x1F3C] = Op1F3C;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x101F + i] = Op101F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x109F + i] = Op109F;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x10DF + i] = Op10DF;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x111F + i] = Op111F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x115F + i] = Op115F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x119F + i] = Op119F;
        table[0x11DF] = Op11DF;
        table[0x13DF] = Op13DF;
        table[0x1EDF] = Op1EDF;
        table[0x1F1F] = Op1F1F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x1027 + i] = Op1027;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x10A7 + i] = Op10A7;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x10E7 + i] = Op10E7;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x1127 + i] = Op1127;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x1167 + i] = Op1167;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x11A7 + i] = Op11A7;
        table[0x11E7] = Op11E7;
        table[0x13E7] = Op13E7;
        table[0x1EE7] = Op1EE7;
        table[0x1F27] = Op1F27;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x2000 + i + j] = Op2000;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x2080 + i + j] = Op2080;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x20C0 + i + j] = Op20C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x2100 + i + j] = Op2100;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x2140 + i + j] = Op2140;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x2180 + i + j] = Op2180;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x21C0 + i] = Op21C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x23C0 + i] = Op23C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x2EC0 + i] = Op2EC0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x2F00 + i] = Op2F00;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x2008 + i + j] = Op2008;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x2088 + i + j] = Op2088;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x20C8 + i + j] = Op20C8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x2108 + i + j] = Op2108;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x2148 + i + j] = Op2148;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x2188 + i + j] = Op2188;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x21C8 + i] = Op21C8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x23C8 + i] = Op23C8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x2EC8 + i] = Op2EC8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x2F08 + i] = Op2F08;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x2010 + i + j] = Op2010;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x2090 + i + j] = Op2090;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x20D0 + i + j] = Op20D0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x2110 + i + j] = Op2110;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x2150 + i + j] = Op2150;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x2190 + i + j] = Op2190;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x21D0 + i] = Op21D0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x23D0 + i] = Op23D0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x2ED0 + i] = Op2ED0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x2F10 + i] = Op2F10;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x2018 + i + j] = Op2018;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x2098 + i + j] = Op2098;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x20D8 + i + j] = Op20D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x2118 + i + j] = Op2118;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x2158 + i + j] = Op2158;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x2198 + i + j] = Op2198;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x21D8 + i] = Op21D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x23D8 + i] = Op23D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x2ED8 + i] = Op2ED8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x2F18 + i] = Op2F18;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x2020 + i + j] = Op2020;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x20A0 + i + j] = Op20A0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x20E0 + i + j] = Op20E0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x2120 + i + j] = Op2120;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x2160 + i + j] = Op2160;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x21A0 + i + j] = Op21A0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x21E0 + i] = Op21E0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x23E0 + i] = Op23E0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x2EE0 + i] = Op2EE0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x2F20 + i] = Op2F20;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x2028 + i + j] = Op2028;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x20A8 + i + j] = Op20A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x20E8 + i + j] = Op20E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x2128 + i + j] = Op2128;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x2168 + i + j] = Op2168;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x21A8 + i + j] = Op21A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x21E8 + i] = Op21E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x23E8 + i] = Op23E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x2EE8 + i] = Op2EE8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x2F28 + i] = Op2F28;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x2030 + i + j] = Op2030;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x20B0 + i + j] = Op20B0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x20F0 + i + j] = Op20F0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x2130 + i + j] = Op2130;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x2170 + i + j] = Op2170;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x21B0 + i + j] = Op21B0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x21F0 + i] = Op21F0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x23F0 + i] = Op23F0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x2EF0 + i] = Op2EF0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x2F30 + i] = Op2F30;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x2038 + i] = Op2038;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x20B8 + i] = Op20B8;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x20F8 + i] = Op20F8;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x2138 + i] = Op2138;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x2178 + i] = Op2178;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x21B8 + i] = Op21B8;
        table[0x21F8] = Op21F8;
        table[0x23F8] = Op23F8;
        table[0x2EF8] = Op2EF8;
        table[0x2F38] = Op2F38;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x2039 + i] = Op2039;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x20B9 + i] = Op20B9;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x20F9 + i] = Op20F9;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x2139 + i] = Op2139;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x2179 + i] = Op2179;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x21B9 + i] = Op21B9;
        table[0x21F9] = Op21F9;
        table[0x23F9] = Op23F9;
        table[0x2EF9] = Op2EF9;
        table[0x2F39] = Op2F39;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x203A + i] = Op203A;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x20BA + i] = Op20BA;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x20FA + i] = Op20FA;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x213A + i] = Op213A;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x217A + i] = Op217A;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x21BA + i] = Op21BA;
        table[0x21FA] = Op21FA;
        table[0x23FA] = Op23FA;
        table[0x2EFA] = Op2EFA;
        table[0x2F3A] = Op2F3A;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x203B + i] = Op203B;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x20BB + i] = Op20BB;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x20FB + i] = Op20FB;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x213B + i] = Op213B;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x217B + i] = Op217B;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x21BB + i] = Op21BB;
        table[0x21FB] = Op21FB;
        table[0x23FB] = Op23FB;
        table[0x2EFB] = Op2EFB;
        table[0x2F3B] = Op2F3B;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x203C + i] = Op203C;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x20BC + i] = Op20BC;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x20FC + i] = Op20FC;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x213C + i] = Op213C;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x217C + i] = Op217C;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x21BC + i] = Op21BC;
        table[0x21FC] = Op21FC;
        table[0x23FC] = Op23FC;
        table[0x2EFC] = Op2EFC;
        table[0x2F3C] = Op2F3C;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x201F + i] = Op201F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x209F + i] = Op209F;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x20DF + i] = Op20DF;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x211F + i] = Op211F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x215F + i] = Op215F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x219F + i] = Op219F;
        table[0x21DF] = Op21DF;
        table[0x23DF] = Op23DF;
        table[0x2EDF] = Op2EDF;
        table[0x2F1F] = Op2F1F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x2027 + i] = Op2027;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x20A7 + i] = Op20A7;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x20E7 + i] = Op20E7;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x2127 + i] = Op2127;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x2167 + i] = Op2167;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x21A7 + i] = Op21A7;
        table[0x21E7] = Op21E7;
        table[0x23E7] = Op23E7;
        table[0x2EE7] = Op2EE7;
        table[0x2F27] = Op2F27;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x3000 + i + j] = Op3000;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x3080 + i + j] = Op3080;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x30C0 + i + j] = Op30C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x3100 + i + j] = Op3100;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x3140 + i + j] = Op3140;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x3180 + i + j] = Op3180;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x31C0 + i] = Op31C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x33C0 + i] = Op33C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x3EC0 + i] = Op3EC0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x3F00 + i] = Op3F00;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x3008 + i + j] = Op3008;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x3088 + i + j] = Op3088;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x30C8 + i + j] = Op30C8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x3108 + i + j] = Op3108;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x3148 + i + j] = Op3148;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x3188 + i + j] = Op3188;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x31C8 + i] = Op31C8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x33C8 + i] = Op33C8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x3EC8 + i] = Op3EC8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x3F08 + i] = Op3F08;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x3010 + i + j] = Op3010;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x3090 + i + j] = Op3090;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x30D0 + i + j] = Op30D0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x3110 + i + j] = Op3110;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x3150 + i + j] = Op3150;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x3190 + i + j] = Op3190;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x31D0 + i] = Op31D0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x33D0 + i] = Op33D0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x3ED0 + i] = Op3ED0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x3F10 + i] = Op3F10;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x3018 + i + j] = Op3018;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x3098 + i + j] = Op3098;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x30D8 + i + j] = Op30D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x3118 + i + j] = Op3118;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x3158 + i + j] = Op3158;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x3198 + i + j] = Op3198;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x31D8 + i] = Op31D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x33D8 + i] = Op33D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x3ED8 + i] = Op3ED8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x3F18 + i] = Op3F18;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x3020 + i + j] = Op3020;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x30A0 + i + j] = Op30A0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x30E0 + i + j] = Op30E0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x3120 + i + j] = Op3120;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x3160 + i + j] = Op3160;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x31A0 + i + j] = Op31A0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x31E0 + i] = Op31E0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x33E0 + i] = Op33E0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x3EE0 + i] = Op3EE0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x3F20 + i] = Op3F20;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x3028 + i + j] = Op3028;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x30A8 + i + j] = Op30A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x30E8 + i + j] = Op30E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x3128 + i + j] = Op3128;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x3168 + i + j] = Op3168;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x31A8 + i + j] = Op31A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x31E8 + i] = Op31E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x33E8 + i] = Op33E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x3EE8 + i] = Op3EE8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x3F28 + i] = Op3F28;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x3030 + i + j] = Op3030;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x30B0 + i + j] = Op30B0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x30F0 + i + j] = Op30F0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x3130 + i + j] = Op3130;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x3170 + i + j] = Op3170;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x31B0 + i + j] = Op31B0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x31F0 + i] = Op31F0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x33F0 + i] = Op33F0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x3EF0 + i] = Op3EF0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x3F30 + i] = Op3F30;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x3038 + i] = Op3038;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x30B8 + i] = Op30B8;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x30F8 + i] = Op30F8;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x3138 + i] = Op3138;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x3178 + i] = Op3178;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x31B8 + i] = Op31B8;
        table[0x31F8] = Op31F8;
        table[0x33F8] = Op33F8;
        table[0x3EF8] = Op3EF8;
        table[0x3F38] = Op3F38;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x3039 + i] = Op3039;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x30B9 + i] = Op30B9;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x30F9 + i] = Op30F9;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x3139 + i] = Op3139;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x3179 + i] = Op3179;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x31B9 + i] = Op31B9;
        table[0x31F9] = Op31F9;
        table[0x33F9] = Op33F9;
        table[0x3EF9] = Op3EF9;
        table[0x3F39] = Op3F39;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x303A + i] = Op303A;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x30BA + i] = Op30BA;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x30FA + i] = Op30FA;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x313A + i] = Op313A;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x317A + i] = Op317A;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x31BA + i] = Op31BA;
        table[0x31FA] = Op31FA;
        table[0x33FA] = Op33FA;
        table[0x3EFA] = Op3EFA;
        table[0x3F3A] = Op3F3A;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x303B + i] = Op303B;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x30BB + i] = Op30BB;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x30FB + i] = Op30FB;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x313B + i] = Op313B;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x317B + i] = Op317B;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x31BB + i] = Op31BB;
        table[0x31FB] = Op31FB;
        table[0x33FB] = Op33FB;
        table[0x3EFB] = Op3EFB;
        table[0x3F3B] = Op3F3B;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x303C + i] = Op303C;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x30BC + i] = Op30BC;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x30FC + i] = Op30FC;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x313C + i] = Op313C;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x317C + i] = Op317C;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x31BC + i] = Op31BC;
        table[0x31FC] = Op31FC;
        table[0x33FC] = Op33FC;
        table[0x3EFC] = Op3EFC;
        table[0x3F3C] = Op3F3C;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x301F + i] = Op301F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x309F + i] = Op309F;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x30DF + i] = Op30DF;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x311F + i] = Op311F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x315F + i] = Op315F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x319F + i] = Op319F;
        table[0x31DF] = Op31DF;
        table[0x33DF] = Op33DF;
        table[0x3EDF] = Op3EDF;
        table[0x3F1F] = Op3F1F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x3027 + i] = Op3027;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x30A7 + i] = Op30A7;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x30E7 + i] = Op30E7;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x3127 + i] = Op3127;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x3167 + i] = Op3167;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x31A7 + i] = Op31A7;
        table[0x31E7] = Op31E7;
        table[0x33E7] = Op33E7;
        table[0x3EE7] = Op3EE7;
        table[0x3F27] = Op3F27;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x2040 + i + j] = Op2040;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x2048 + i + j] = Op2048;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x2050 + i + j] = Op2050;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x2058 + i + j] = Op2058;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x2060 + i + j] = Op2060;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x2068 + i + j] = Op2068;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x2070 + i + j] = Op2070;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x2078 + i] = Op2078;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x2079 + i] = Op2079;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x207A + i] = Op207A;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x207B + i] = Op207B;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x207C + i] = Op207C;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x205F + i] = Op205F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x2067 + i] = Op2067;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x3040 + i + j] = Op3040;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x3048 + i + j] = Op3048;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x3050 + i + j] = Op3050;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x3058 + i + j] = Op3058;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x3060 + i + j] = Op3060;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x3068 + i + j] = Op3068;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x3070 + i + j] = Op3070;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x3078 + i] = Op3078;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x3079 + i] = Op3079;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x307A + i] = Op307A;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x307B + i] = Op307B;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x307C + i] = Op307C;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x305F + i] = Op305F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x3067 + i] = Op3067;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4000 + i] = Op4000;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4010 + i] = Op4010;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4018 + i] = Op4018;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4020 + i] = Op4020;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4028 + i] = Op4028;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4030 + i] = Op4030;
        table[0x4038] = Op4038;
        table[0x4039] = Op4039;
        table[0x401F] = Op401F;
        table[0x4027] = Op4027;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4040 + i] = Op4040;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4050 + i] = Op4050;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4058 + i] = Op4058;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4060 + i] = Op4060;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4068 + i] = Op4068;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4070 + i] = Op4070;
        table[0x4078] = Op4078;
        table[0x4079] = Op4079;
        table[0x405F] = Op405F;
        table[0x4067] = Op4067;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4080 + i] = Op4080;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4090 + i] = Op4090;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4098 + i] = Op4098;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x40A0 + i] = Op40A0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x40A8 + i] = Op40A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x40B0 + i] = Op40B0;
        table[0x40B8] = Op40B8;
        table[0x40B9] = Op40B9;
        table[0x409F] = Op409F;
        table[0x40A7] = Op40A7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4200 + i] = Op4200;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4210 + i] = Op4210;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4218 + i] = Op4218;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4220 + i] = Op4220;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4228 + i] = Op4228;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4230 + i] = Op4230;
        table[0x4238] = Op4238;
        table[0x4239] = Op4239;
        table[0x421F] = Op421F;
        table[0x4227] = Op4227;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4240 + i] = Op4240;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4250 + i] = Op4250;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4258 + i] = Op4258;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4260 + i] = Op4260;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4268 + i] = Op4268;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4270 + i] = Op4270;
        table[0x4278] = Op4278;
        table[0x4279] = Op4279;
        table[0x425F] = Op425F;
        table[0x4267] = Op4267;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4280 + i] = Op4280;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4290 + i] = Op4290;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4298 + i] = Op4298;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x42A0 + i] = Op42A0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x42A8 + i] = Op42A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x42B0 + i] = Op42B0;
        table[0x42B8] = Op42B8;
        table[0x42B9] = Op42B9;
        table[0x429F] = Op429F;
        table[0x42A7] = Op42A7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4400 + i] = Op4400;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4410 + i] = Op4410;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4418 + i] = Op4418;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4420 + i] = Op4420;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4428 + i] = Op4428;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4430 + i] = Op4430;
        table[0x4438] = Op4438;
        table[0x4439] = Op4439;
        table[0x441F] = Op441F;
        table[0x4427] = Op4427;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4440 + i] = Op4440;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4450 + i] = Op4450;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4458 + i] = Op4458;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4460 + i] = Op4460;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4468 + i] = Op4468;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4470 + i] = Op4470;
        table[0x4478] = Op4478;
        table[0x4479] = Op4479;
        table[0x445F] = Op445F;
        table[0x4467] = Op4467;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4480 + i] = Op4480;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4490 + i] = Op4490;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4498 + i] = Op4498;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x44A0 + i] = Op44A0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x44A8 + i] = Op44A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x44B0 + i] = Op44B0;
        table[0x44B8] = Op44B8;
        table[0x44B9] = Op44B9;
        table[0x449F] = Op449F;
        table[0x44A7] = Op44A7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4600 + i] = Op4600;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4610 + i] = Op4610;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4618 + i] = Op4618;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4620 + i] = Op4620;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4628 + i] = Op4628;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4630 + i] = Op4630;
        table[0x4638] = Op4638;
        table[0x4639] = Op4639;
        table[0x461F] = Op461F;
        table[0x4627] = Op4627;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4640 + i] = Op4640;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4650 + i] = Op4650;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4658 + i] = Op4658;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4660 + i] = Op4660;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4668 + i] = Op4668;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4670 + i] = Op4670;
        table[0x4678] = Op4678;
        table[0x4679] = Op4679;
        table[0x465F] = Op465F;
        table[0x4667] = Op4667;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4680 + i] = Op4680;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4690 + i] = Op4690;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4698 + i] = Op4698;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x46A0 + i] = Op46A0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x46A8 + i] = Op46A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x46B0 + i] = Op46B0;
        table[0x46B8] = Op46B8;
        table[0x46B9] = Op46B9;
        table[0x469F] = Op469F;
        table[0x46A7] = Op46A7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x40C0 + i] = Op40C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x40D0 + i] = Op40D0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x40D8 + i] = Op40D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x40E0 + i] = Op40E0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x40E8 + i] = Op40E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x40F0 + i] = Op40F0;
        table[0x40F8] = Op40F8;
        table[0x40F9] = Op40F9;
        table[0x40DF] = Op40DF;
        table[0x40E7] = Op40E7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x44C0 + i] = Op44C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x44D0 + i] = Op44D0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x44D8 + i] = Op44D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x44E0 + i] = Op44E0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x44E8 + i] = Op44E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x44F0 + i] = Op44F0;
        table[0x44F8] = Op44F8;
        table[0x44F9] = Op44F9;
        table[0x44FA] = Op44FA;
        table[0x44FB] = Op44FB;
        table[0x44FC] = Op44FC;
        table[0x44DF] = Op44DF;
        table[0x44E7] = Op44E7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x46C0 + i] = Op46C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x46D0 + i] = Op46D0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x46D8 + i] = Op46D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x46E0 + i] = Op46E0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x46E8 + i] = Op46E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x46F0 + i] = Op46F0;
        table[0x46F8] = Op46F8;
        table[0x46F9] = Op46F9;
        table[0x46FA] = Op46FA;
        table[0x46FB] = Op46FB;
        table[0x46FC] = Op46FC;
        table[0x46DF] = Op46DF;
        table[0x46E7] = Op46E7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4800 + i] = Op4800;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4810 + i] = Op4810;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4818 + i] = Op4818;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4820 + i] = Op4820;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4828 + i] = Op4828;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4830 + i] = Op4830;
        table[0x4838] = Op4838;
        table[0x4839] = Op4839;
        table[0x481F] = Op481F;
        table[0x4827] = Op4827;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4850 + i] = Op4850;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4868 + i] = Op4868;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4870 + i] = Op4870;
        table[0x4878] = Op4878;
        table[0x4879] = Op4879;
        table[0x487A] = Op487A;
        table[0x487B] = Op487B;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4840 + i] = Op4840;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4890 + i] = Op4890;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x48A0 + i] = Op48A0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x48A8 + i] = Op48A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x48B0 + i] = Op48B0;
        table[0x48B8] = Op48B8;
        table[0x48B9] = Op48B9;
        table[0x48A7] = Op48A7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x48D0 + i] = Op48D0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x48E0 + i] = Op48E0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x48E8 + i] = Op48E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x48F0 + i] = Op48F0;
        table[0x48F8] = Op48F8;
        table[0x48F9] = Op48F9;
        table[0x48E7] = Op48E7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4880 + i] = Op4880;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x48C0 + i] = Op48C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4A00 + i] = Op4A00;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4A10 + i] = Op4A10;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4A18 + i] = Op4A18;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4A20 + i] = Op4A20;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4A28 + i] = Op4A28;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4A30 + i] = Op4A30;
        table[0x4A38] = Op4A38;
        table[0x4A39] = Op4A39;
        table[0x4A1F] = Op4A1F;
        table[0x4A27] = Op4A27;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4A40 + i] = Op4A40;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4A50 + i] = Op4A50;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4A58 + i] = Op4A58;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4A60 + i] = Op4A60;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4A68 + i] = Op4A68;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4A70 + i] = Op4A70;
        table[0x4A78] = Op4A78;
        table[0x4A79] = Op4A79;
        table[0x4A5F] = Op4A5F;
        table[0x4A67] = Op4A67;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4A80 + i] = Op4A80;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4A90 + i] = Op4A90;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4A98 + i] = Op4A98;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4AA0 + i] = Op4AA0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4AA8 + i] = Op4AA8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4AB0 + i] = Op4AB0;
        table[0x4AB8] = Op4AB8;
        table[0x4AB9] = Op4AB9;
        table[0x4A9F] = Op4A9F;
        table[0x4AA7] = Op4AA7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4AC0 + i] = Op4AC0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4AD0 + i] = Op4AD0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4AD8 + i] = Op4AD8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4AE0 + i] = Op4AE0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4AE8 + i] = Op4AE8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4AF0 + i] = Op4AF0;
        table[0x4AF8] = Op4AF8;
        table[0x4AF9] = Op4AF9;
        table[0x4ADF] = Op4ADF;
        table[0x4AE7] = Op4AE7;
        table[0x4AFC] = Op4AFC;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4C90 + i] = Op4C90;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4C98 + i] = Op4C98;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4CA8 + i] = Op4CA8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4CB0 + i] = Op4CB0;
        table[0x4CB8] = Op4CB8;
        table[0x4CB9] = Op4CB9;
        table[0x4CBA] = Op4CBA;
        table[0x4CBB] = Op4CBB;
        table[0x4C9F] = Op4C9F;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4CD0 + i] = Op4CD0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x4CD8 + i] = Op4CD8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4CE8 + i] = Op4CE8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4CF0 + i] = Op4CF0;
        table[0x4CF8] = Op4CF8;
        table[0x4CF9] = Op4CF9;
        table[0x4CFA] = Op4CFA;
        table[0x4CFB] = Op4CFB;
        table[0x4CDF] = Op4CDF;
        for (int i = 0x0000; i <= 0x000F; i += 0x0001)
            table[0x4E40 + i] = Op4E40;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4E50 + i] = Op4E50;
        table[0x4E57] = Op4E57;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4E58 + i] = Op4E58;
        table[0x4E5F] = Op4E5F;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4E60 + i] = Op4E60;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4E68 + i] = Op4E68;
        table[0x4E70] = Op4E70;
        table[0x4E71] = Op4E71;
        table[0x4E72] = Op4E72;
        table[0x4E73] = Op4E73;
        table[0x4E75] = Op4E75;
        table[0x4E76] = Op4E76;
        table[0x4E77] = Op4E77;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4E90 + i] = Op4E90;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4EA8 + i] = Op4EA8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4EB0 + i] = Op4EB0;
        table[0x4EB8] = Op4EB8;
        table[0x4EB9] = Op4EB9;
        table[0x4EBA] = Op4EBA;
        table[0x4EBB] = Op4EBB;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4ED0 + i] = Op4ED0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4EE8 + i] = Op4EE8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x4EF0 + i] = Op4EF0;
        table[0x4EF8] = Op4EF8;
        table[0x4EF9] = Op4EF9;
        table[0x4EFA] = Op4EFA;
        table[0x4EFB] = Op4EFB;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x4180 + i + j] = Op4180;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x4190 + i + j] = Op4190;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x4198 + i + j] = Op4198;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x41A0 + i + j] = Op41A0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x41A8 + i + j] = Op41A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x41B0 + i + j] = Op41B0;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x41B8 + i] = Op41B8;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x41B9 + i] = Op41B9;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x41BA + i] = Op41BA;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x41BB + i] = Op41BB;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x41BC + i] = Op41BC;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x419F + i] = Op419F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x41A7 + i] = Op41A7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x41D0 + i + j] = Op41D0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x41E8 + i + j] = Op41E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x41F0 + i + j] = Op41F0;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x41F8 + i] = Op41F8;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x41F9 + i] = Op41F9;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x41FA + i] = Op41FA;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x41FB + i] = Op41FB;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x50C0 + i] = Op50C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x51C0 + i] = Op51C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x52C0 + i] = Op52C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x53C0 + i] = Op53C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x54C0 + i] = Op54C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x55C0 + i] = Op55C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x56C0 + i] = Op56C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x57C0 + i] = Op57C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x58C0 + i] = Op58C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x59C0 + i] = Op59C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x5AC0 + i] = Op5AC0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x5BC0 + i] = Op5BC0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x5CC0 + i] = Op5CC0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x5DC0 + i] = Op5DC0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x5EC0 + i] = Op5EC0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x5FC0 + i] = Op5FC0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x50D0 + i] = Op50D0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x51D0 + i] = Op51D0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x52D0 + i] = Op52D0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x53D0 + i] = Op53D0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x54D0 + i] = Op54D0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x55D0 + i] = Op55D0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x56D0 + i] = Op56D0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x57D0 + i] = Op57D0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x58D0 + i] = Op58D0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x59D0 + i] = Op59D0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x5AD0 + i] = Op5AD0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x5BD0 + i] = Op5BD0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x5CD0 + i] = Op5CD0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x5DD0 + i] = Op5DD0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x5ED0 + i] = Op5ED0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x5FD0 + i] = Op5FD0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x50D8 + i] = Op50D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x51D8 + i] = Op51D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x52D8 + i] = Op52D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x53D8 + i] = Op53D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x54D8 + i] = Op54D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x55D8 + i] = Op55D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x56D8 + i] = Op56D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x57D8 + i] = Op57D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x58D8 + i] = Op58D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x59D8 + i] = Op59D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x5AD8 + i] = Op5AD8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x5BD8 + i] = Op5BD8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x5CD8 + i] = Op5CD8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x5DD8 + i] = Op5DD8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x5ED8 + i] = Op5ED8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x5FD8 + i] = Op5FD8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x50E0 + i] = Op50E0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x51E0 + i] = Op51E0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x52E0 + i] = Op52E0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x53E0 + i] = Op53E0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x54E0 + i] = Op54E0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x55E0 + i] = Op55E0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x56E0 + i] = Op56E0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x57E0 + i] = Op57E0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x58E0 + i] = Op58E0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x59E0 + i] = Op59E0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x5AE0 + i] = Op5AE0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x5BE0 + i] = Op5BE0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x5CE0 + i] = Op5CE0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x5DE0 + i] = Op5DE0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x5EE0 + i] = Op5EE0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x5FE0 + i] = Op5FE0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x50E8 + i] = Op50E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x51E8 + i] = Op51E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x52E8 + i] = Op52E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x53E8 + i] = Op53E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x54E8 + i] = Op54E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x55E8 + i] = Op55E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x56E8 + i] = Op56E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x57E8 + i] = Op57E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x58E8 + i] = Op58E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x59E8 + i] = Op59E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x5AE8 + i] = Op5AE8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x5BE8 + i] = Op5BE8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x5CE8 + i] = Op5CE8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x5DE8 + i] = Op5DE8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x5EE8 + i] = Op5EE8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x5FE8 + i] = Op5FE8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x50F0 + i] = Op50F0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x51F0 + i] = Op51F0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x52F0 + i] = Op52F0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x53F0 + i] = Op53F0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x54F0 + i] = Op54F0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x55F0 + i] = Op55F0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x56F0 + i] = Op56F0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x57F0 + i] = Op57F0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x58F0 + i] = Op58F0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x59F0 + i] = Op59F0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x5AF0 + i] = Op5AF0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x5BF0 + i] = Op5BF0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x5CF0 + i] = Op5CF0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x5DF0 + i] = Op5DF0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x5EF0 + i] = Op5EF0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x5FF0 + i] = Op5FF0;
        table[0x50F8] = Op50F8;
        table[0x51F8] = Op51F8;
        table[0x52F8] = Op52F8;
        table[0x53F8] = Op53F8;
        table[0x54F8] = Op54F8;
        table[0x55F8] = Op55F8;
        table[0x56F8] = Op56F8;
        table[0x57F8] = Op57F8;
        table[0x58F8] = Op58F8;
        table[0x59F8] = Op59F8;
        table[0x5AF8] = Op5AF8;
        table[0x5BF8] = Op5BF8;
        table[0x5CF8] = Op5CF8;
        table[0x5DF8] = Op5DF8;
        table[0x5EF8] = Op5EF8;
        table[0x5FF8] = Op5FF8;
        table[0x50F9] = Op50F9;
        table[0x51F9] = Op51F9;
        table[0x52F9] = Op52F9;
        table[0x53F9] = Op53F9;
        table[0x54F9] = Op54F9;
        table[0x55F9] = Op55F9;
        table[0x56F9] = Op56F9;
        table[0x57F9] = Op57F9;
        table[0x58F9] = Op58F9;
        table[0x59F9] = Op59F9;
        table[0x5AF9] = Op5AF9;
        table[0x5BF9] = Op5BF9;
        table[0x5CF9] = Op5CF9;
        table[0x5DF9] = Op5DF9;
        table[0x5EF9] = Op5EF9;
        table[0x5FF9] = Op5FF9;
        table[0x50DF] = Op50DF;
        table[0x51DF] = Op51DF;
        table[0x52DF] = Op52DF;
        table[0x53DF] = Op53DF;
        table[0x54DF] = Op54DF;
        table[0x55DF] = Op55DF;
        table[0x56DF] = Op56DF;
        table[0x57DF] = Op57DF;
        table[0x58DF] = Op58DF;
        table[0x59DF] = Op59DF;
        table[0x5ADF] = Op5ADF;
        table[0x5BDF] = Op5BDF;
        table[0x5CDF] = Op5CDF;
        table[0x5DDF] = Op5DDF;
        table[0x5EDF] = Op5EDF;
        table[0x5FDF] = Op5FDF;
        table[0x50E7] = Op50E7;
        table[0x51E7] = Op51E7;
        table[0x52E7] = Op52E7;
        table[0x53E7] = Op53E7;
        table[0x54E7] = Op54E7;
        table[0x55E7] = Op55E7;
        table[0x56E7] = Op56E7;
        table[0x57E7] = Op57E7;
        table[0x58E7] = Op58E7;
        table[0x59E7] = Op59E7;
        table[0x5AE7] = Op5AE7;
        table[0x5BE7] = Op5BE7;
        table[0x5CE7] = Op5CE7;
        table[0x5DE7] = Op5DE7;
        table[0x5EE7] = Op5EE7;
        table[0x5FE7] = Op5FE7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x50C8 + i] = Op50C8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x51C8 + i] = Op51C8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x52C8 + i] = Op52C8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x53C8 + i] = Op53C8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x54C8 + i] = Op54C8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x55C8 + i] = Op55C8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x56C8 + i] = Op56C8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x57C8 + i] = Op57C8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x58C8 + i] = Op58C8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x59C8 + i] = Op59C8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x5AC8 + i] = Op5AC8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x5BC8 + i] = Op5BC8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x5CC8 + i] = Op5CC8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x5DC8 + i] = Op5DC8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x5EC8 + i] = Op5EC8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0x5FC8 + i] = Op5FC8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5000 + i + j] = Op5000;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5010 + i + j] = Op5010;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5018 + i + j] = Op5018;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5020 + i + j] = Op5020;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5028 + i + j] = Op5028;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5030 + i + j] = Op5030;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x5038 + i] = Op5038;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x5039 + i] = Op5039;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x501F + i] = Op501F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x5027 + i] = Op5027;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5040 + i + j] = Op5040;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5048 + i + j] = Op5048;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5050 + i + j] = Op5050;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5058 + i + j] = Op5058;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5060 + i + j] = Op5060;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5068 + i + j] = Op5068;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5070 + i + j] = Op5070;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x5078 + i] = Op5078;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x5079 + i] = Op5079;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x505F + i] = Op505F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x5067 + i] = Op5067;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5080 + i + j] = Op5080;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5088 + i + j] = Op5088;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5090 + i + j] = Op5090;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5098 + i + j] = Op5098;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x50A0 + i + j] = Op50A0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x50A8 + i + j] = Op50A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x50B0 + i + j] = Op50B0;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x50B8 + i] = Op50B8;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x50B9 + i] = Op50B9;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x509F + i] = Op509F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x50A7 + i] = Op50A7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5100 + i + j] = Op5100;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5110 + i + j] = Op5110;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5118 + i + j] = Op5118;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5120 + i + j] = Op5120;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5128 + i + j] = Op5128;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5130 + i + j] = Op5130;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x5138 + i] = Op5138;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x5139 + i] = Op5139;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x511F + i] = Op511F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x5127 + i] = Op5127;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5140 + i + j] = Op5140;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5148 + i + j] = Op5148;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5150 + i + j] = Op5150;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5158 + i + j] = Op5158;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5160 + i + j] = Op5160;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5168 + i + j] = Op5168;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5170 + i + j] = Op5170;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x5178 + i] = Op5178;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x5179 + i] = Op5179;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x515F + i] = Op515F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x5167 + i] = Op5167;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5180 + i + j] = Op5180;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5188 + i + j] = Op5188;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5190 + i + j] = Op5190;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x5198 + i + j] = Op5198;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x51A0 + i + j] = Op51A0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x51A8 + i + j] = Op51A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x51B0 + i + j] = Op51B0;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x51B8 + i] = Op51B8;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x51B9 + i] = Op51B9;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x519F + i] = Op519F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x51A7 + i] = Op51A7;
        for (int i = 0x0001; i <= 0x00FF; i += 0x0001)
            table[0x6200 + i] = Op6201;
        for (int i = 0x0001; i <= 0x00FF; i += 0x0001)
            table[0x6300 + i] = Op6301;
        for (int i = 0x0001; i <= 0x00FF; i += 0x0001)
            table[0x6400 + i] = Op6401;
        for (int i = 0x0001; i <= 0x00FF; i += 0x0001)
            table[0x6500 + i] = Op6501;
        for (int i = 0x0001; i <= 0x00FF; i += 0x0001)
            table[0x6600 + i] = Op6601;
        for (int i = 0x0001; i <= 0x00FF; i += 0x0001)
            table[0x6700 + i] = Op6701;
        for (int i = 0x0001; i <= 0x00FF; i += 0x0001)
            table[0x6800 + i] = Op6801;
        for (int i = 0x0001; i <= 0x00FF; i += 0x0001)
            table[0x6900 + i] = Op6901;
        for (int i = 0x0001; i <= 0x00FF; i += 0x0001)
            table[0x6A00 + i] = Op6A01;
        for (int i = 0x0001; i <= 0x00FF; i += 0x0001)
            table[0x6B00 + i] = Op6B01;
        for (int i = 0x0001; i <= 0x00FF; i += 0x0001)
            table[0x6C00 + i] = Op6C01;
        for (int i = 0x0001; i <= 0x00FF; i += 0x0001)
            table[0x6D00 + i] = Op6D01;
        for (int i = 0x0001; i <= 0x00FF; i += 0x0001)
            table[0x6E00 + i] = Op6E01;
        for (int i = 0x0001; i <= 0x00FF; i += 0x0001)
            table[0x6F00 + i] = Op6F01;
        table[0x6200] = Op6200;
        table[0x6300] = Op6300;
        table[0x6400] = Op6400;
        table[0x6500] = Op6500;
        table[0x6600] = Op6600;
        table[0x6700] = Op6700;
        table[0x6800] = Op6800;
        table[0x6900] = Op6900;
        table[0x6A00] = Op6A00;
        table[0x6B00] = Op6B00;
        table[0x6C00] = Op6C00;
        table[0x6D00] = Op6D00;
        table[0x6E00] = Op6E00;
        table[0x6F00] = Op6F00;
        for (int i = 0x0001; i <= 0x00FF; i += 0x0001)
            table[0x6000 + i] = Op6001;
        table[0x6000] = Op6000;
        for (int i = 0x0001; i <= 0x00FF; i += 0x0001)
            table[0x6100 + i] = Op6101;
        table[0x6100] = Op6100;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            for (int j = 0x0000; j <= 0x00FF; j += 0x0001)
                table[0x7000 + i + j] = Op7000;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x8000 + i + j] = Op8000;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x8010 + i + j] = Op8010;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x8018 + i + j] = Op8018;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x8020 + i + j] = Op8020;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x8028 + i + j] = Op8028;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x8030 + i + j] = Op8030;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x8038 + i] = Op8038;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x8039 + i] = Op8039;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x803A + i] = Op803A;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x803B + i] = Op803B;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x803C + i] = Op803C;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x801F + i] = Op801F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x8027 + i] = Op8027;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x8040 + i + j] = Op8040;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x8050 + i + j] = Op8050;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x8058 + i + j] = Op8058;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x8060 + i + j] = Op8060;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x8068 + i + j] = Op8068;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x8070 + i + j] = Op8070;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x8078 + i] = Op8078;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x8079 + i] = Op8079;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x807A + i] = Op807A;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x807B + i] = Op807B;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x807C + i] = Op807C;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x805F + i] = Op805F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x8067 + i] = Op8067;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x8080 + i + j] = Op8080;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x8090 + i + j] = Op8090;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x8098 + i + j] = Op8098;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x80A0 + i + j] = Op80A0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x80A8 + i + j] = Op80A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x80B0 + i + j] = Op80B0;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x80B8 + i] = Op80B8;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x80B9 + i] = Op80B9;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x80BA + i] = Op80BA;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x80BB + i] = Op80BB;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x80BC + i] = Op80BC;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x809F + i] = Op809F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x80A7 + i] = Op80A7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x8110 + i + j] = Op8110;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x8118 + i + j] = Op8118;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x8120 + i + j] = Op8120;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x8128 + i + j] = Op8128;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x8130 + i + j] = Op8130;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x8138 + i] = Op8138;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x8139 + i] = Op8139;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x811F + i] = Op811F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x8127 + i] = Op8127;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x8150 + i + j] = Op8150;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x8158 + i + j] = Op8158;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x8160 + i + j] = Op8160;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x8168 + i + j] = Op8168;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x8170 + i + j] = Op8170;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x8178 + i] = Op8178;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x8179 + i] = Op8179;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x815F + i] = Op815F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x8167 + i] = Op8167;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x8190 + i + j] = Op8190;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x8198 + i + j] = Op8198;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x81A0 + i + j] = Op81A0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x81A8 + i + j] = Op81A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x81B0 + i + j] = Op81B0;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x81B8 + i] = Op81B8;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x81B9 + i] = Op81B9;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x819F + i] = Op819F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x81A7 + i] = Op81A7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x8100 + i + j] = Op8100;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x8108 + i + j] = Op8108;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x810F + i] = Op810F;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x8F08 + i] = Op8F08;
        table[0x8F0F] = Op8F0F;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x80C0 + i + j] = Op80C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x80D0 + i + j] = Op80D0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x80D8 + i + j] = Op80D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x80E0 + i + j] = Op80E0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x80E8 + i + j] = Op80E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x80F0 + i + j] = Op80F0;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x80F8 + i] = Op80F8;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x80F9 + i] = Op80F9;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x80FA + i] = Op80FA;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x80FB + i] = Op80FB;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x80FC + i] = Op80FC;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x80DF + i] = Op80DF;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x80E7 + i] = Op80E7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x81C0 + i + j] = Op81C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x81D0 + i + j] = Op81D0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x81D8 + i + j] = Op81D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x81E0 + i + j] = Op81E0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x81E8 + i + j] = Op81E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x81F0 + i + j] = Op81F0;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x81F8 + i] = Op81F8;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x81F9 + i] = Op81F9;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x81FA + i] = Op81FA;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x81FB + i] = Op81FB;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x81FC + i] = Op81FC;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x81DF + i] = Op81DF;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x81E7 + i] = Op81E7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9000 + i + j] = Op9000;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9008 + i + j] = Op9008;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9010 + i + j] = Op9010;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9018 + i + j] = Op9018;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9020 + i + j] = Op9020;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9028 + i + j] = Op9028;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9030 + i + j] = Op9030;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x9038 + i] = Op9038;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x9039 + i] = Op9039;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x903A + i] = Op903A;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x903B + i] = Op903B;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x903C + i] = Op903C;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x901F + i] = Op901F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x9027 + i] = Op9027;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9040 + i + j] = Op9040;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9048 + i + j] = Op9048;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9050 + i + j] = Op9050;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9058 + i + j] = Op9058;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9060 + i + j] = Op9060;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9068 + i + j] = Op9068;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9070 + i + j] = Op9070;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x9078 + i] = Op9078;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x9079 + i] = Op9079;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x907A + i] = Op907A;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x907B + i] = Op907B;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x907C + i] = Op907C;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x905F + i] = Op905F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x9067 + i] = Op9067;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9080 + i + j] = Op9080;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9088 + i + j] = Op9088;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9090 + i + j] = Op9090;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9098 + i + j] = Op9098;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x90A0 + i + j] = Op90A0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x90A8 + i + j] = Op90A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x90B0 + i + j] = Op90B0;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x90B8 + i] = Op90B8;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x90B9 + i] = Op90B9;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x90BA + i] = Op90BA;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x90BB + i] = Op90BB;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x90BC + i] = Op90BC;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x909F + i] = Op909F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x90A7 + i] = Op90A7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9110 + i + j] = Op9110;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9118 + i + j] = Op9118;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9120 + i + j] = Op9120;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9128 + i + j] = Op9128;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9130 + i + j] = Op9130;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x9138 + i] = Op9138;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x9139 + i] = Op9139;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x911F + i] = Op911F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x9127 + i] = Op9127;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9150 + i + j] = Op9150;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9158 + i + j] = Op9158;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9160 + i + j] = Op9160;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9168 + i + j] = Op9168;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9170 + i + j] = Op9170;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x9178 + i] = Op9178;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x9179 + i] = Op9179;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x915F + i] = Op915F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x9167 + i] = Op9167;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9190 + i + j] = Op9190;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9198 + i + j] = Op9198;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x91A0 + i + j] = Op91A0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x91A8 + i + j] = Op91A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x91B0 + i + j] = Op91B0;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x91B8 + i] = Op91B8;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x91B9 + i] = Op91B9;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x919F + i] = Op919F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x91A7 + i] = Op91A7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9100 + i + j] = Op9100;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9140 + i + j] = Op9140;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x9180 + i + j] = Op9180;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x9108 + i + j] = Op9108;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x9148 + i + j] = Op9148;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0x9188 + i + j] = Op9188;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x910F + i] = Op910F;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x914F + i] = Op914F;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0x918F + i] = Op918F;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x9F08 + i] = Op9F08;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x9F48 + i] = Op9F48;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0x9F88 + i] = Op9F88;
        table[0x9F0F] = Op9F0F;
        table[0x9F4F] = Op9F4F;
        table[0x9F8F] = Op9F8F;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x90C0 + i + j] = Op90C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x90C8 + i + j] = Op90C8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x90D0 + i + j] = Op90D0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x90D8 + i + j] = Op90D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x90E0 + i + j] = Op90E0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x90E8 + i + j] = Op90E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x90F0 + i + j] = Op90F0;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x90F8 + i] = Op90F8;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x90F9 + i] = Op90F9;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x90FA + i] = Op90FA;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x90FB + i] = Op90FB;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x90FC + i] = Op90FC;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x90DF + i] = Op90DF;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x90E7 + i] = Op90E7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x91C0 + i + j] = Op91C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x91C8 + i + j] = Op91C8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x91D0 + i + j] = Op91D0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x91D8 + i + j] = Op91D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x91E0 + i + j] = Op91E0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x91E8 + i + j] = Op91E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0x91F0 + i + j] = Op91F0;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x91F8 + i] = Op91F8;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x91F9 + i] = Op91F9;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x91FA + i] = Op91FA;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x91FB + i] = Op91FB;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x91FC + i] = Op91FC;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x91DF + i] = Op91DF;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0x91E7 + i] = Op91E7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB000 + i + j] = OpB000;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB008 + i + j] = OpB008;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB010 + i + j] = OpB010;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB018 + i + j] = OpB018;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB020 + i + j] = OpB020;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB028 + i + j] = OpB028;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB030 + i + j] = OpB030;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB038 + i] = OpB038;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB039 + i] = OpB039;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB03A + i] = OpB03A;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB03B + i] = OpB03B;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB03C + i] = OpB03C;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB01F + i] = OpB01F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB027 + i] = OpB027;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB040 + i + j] = OpB040;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB048 + i + j] = OpB048;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB050 + i + j] = OpB050;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB058 + i + j] = OpB058;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB060 + i + j] = OpB060;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB068 + i + j] = OpB068;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB070 + i + j] = OpB070;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB078 + i] = OpB078;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB079 + i] = OpB079;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB07A + i] = OpB07A;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB07B + i] = OpB07B;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB07C + i] = OpB07C;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB05F + i] = OpB05F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB067 + i] = OpB067;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB080 + i + j] = OpB080;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB088 + i + j] = OpB088;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB090 + i + j] = OpB090;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB098 + i + j] = OpB098;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB0A0 + i + j] = OpB0A0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB0A8 + i + j] = OpB0A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB0B0 + i + j] = OpB0B0;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB0B8 + i] = OpB0B8;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB0B9 + i] = OpB0B9;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB0BA + i] = OpB0BA;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB0BB + i] = OpB0BB;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB0BC + i] = OpB0BC;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB09F + i] = OpB09F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB0A7 + i] = OpB0A7;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0xB108 + i + j] = OpB108;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0xB148 + i + j] = OpB148;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0xB188 + i + j] = OpB188;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0xB10F + i] = OpB10F;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0xB14F + i] = OpB14F;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0xB18F + i] = OpB18F;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0xBF08 + i] = OpBF08;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0xBF48 + i] = OpBF48;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0xBF88 + i] = OpBF88;
        table[0xBF0F] = OpBF0F;
        table[0xBF4F] = OpBF4F;
        table[0xBF8F] = OpBF8F;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB100 + i + j] = OpB100;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB110 + i + j] = OpB110;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB118 + i + j] = OpB118;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB120 + i + j] = OpB120;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB128 + i + j] = OpB128;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB130 + i + j] = OpB130;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB138 + i] = OpB138;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB139 + i] = OpB139;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB11F + i] = OpB11F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB127 + i] = OpB127;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB140 + i + j] = OpB140;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB150 + i + j] = OpB150;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB158 + i + j] = OpB158;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB160 + i + j] = OpB160;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB168 + i + j] = OpB168;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB170 + i + j] = OpB170;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB178 + i] = OpB178;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB179 + i] = OpB179;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB15F + i] = OpB15F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB167 + i] = OpB167;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB180 + i + j] = OpB180;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB190 + i + j] = OpB190;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB198 + i + j] = OpB198;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB1A0 + i + j] = OpB1A0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB1A8 + i + j] = OpB1A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB1B0 + i + j] = OpB1B0;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB1B8 + i] = OpB1B8;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB1B9 + i] = OpB1B9;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB19F + i] = OpB19F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB1A7 + i] = OpB1A7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB0C0 + i + j] = OpB0C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB0C8 + i + j] = OpB0C8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB0D0 + i + j] = OpB0D0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB0D8 + i + j] = OpB0D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB0E0 + i + j] = OpB0E0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB0E8 + i + j] = OpB0E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB0F0 + i + j] = OpB0F0;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB0F8 + i] = OpB0F8;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB0F9 + i] = OpB0F9;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB0FA + i] = OpB0FA;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB0FB + i] = OpB0FB;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB0FC + i] = OpB0FC;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB0DF + i] = OpB0DF;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB0E7 + i] = OpB0E7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB1C0 + i + j] = OpB1C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB1C8 + i + j] = OpB1C8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB1D0 + i + j] = OpB1D0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB1D8 + i + j] = OpB1D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB1E0 + i + j] = OpB1E0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB1E8 + i + j] = OpB1E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xB1F0 + i + j] = OpB1F0;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB1F8 + i] = OpB1F8;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB1F9 + i] = OpB1F9;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB1FA + i] = OpB1FA;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB1FB + i] = OpB1FB;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB1FC + i] = OpB1FC;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB1DF + i] = OpB1DF;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xB1E7 + i] = OpB1E7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC000 + i + j] = OpC000;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC010 + i + j] = OpC010;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC018 + i + j] = OpC018;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC020 + i + j] = OpC020;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC028 + i + j] = OpC028;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC030 + i + j] = OpC030;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC038 + i] = OpC038;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC039 + i] = OpC039;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC03A + i] = OpC03A;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC03B + i] = OpC03B;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC03C + i] = OpC03C;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC01F + i] = OpC01F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC027 + i] = OpC027;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC040 + i + j] = OpC040;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC050 + i + j] = OpC050;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC058 + i + j] = OpC058;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC060 + i + j] = OpC060;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC068 + i + j] = OpC068;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC070 + i + j] = OpC070;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC078 + i] = OpC078;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC079 + i] = OpC079;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC07A + i] = OpC07A;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC07B + i] = OpC07B;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC07C + i] = OpC07C;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC05F + i] = OpC05F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC067 + i] = OpC067;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC080 + i + j] = OpC080;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC090 + i + j] = OpC090;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC098 + i + j] = OpC098;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC0A0 + i + j] = OpC0A0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC0A8 + i + j] = OpC0A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC0B0 + i + j] = OpC0B0;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC0B8 + i] = OpC0B8;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC0B9 + i] = OpC0B9;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC0BA + i] = OpC0BA;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC0BB + i] = OpC0BB;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC0BC + i] = OpC0BC;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC09F + i] = OpC09F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC0A7 + i] = OpC0A7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC110 + i + j] = OpC110;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC118 + i + j] = OpC118;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC120 + i + j] = OpC120;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC128 + i + j] = OpC128;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC130 + i + j] = OpC130;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC138 + i] = OpC138;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC139 + i] = OpC139;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC11F + i] = OpC11F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC127 + i] = OpC127;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC150 + i + j] = OpC150;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC158 + i + j] = OpC158;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC160 + i + j] = OpC160;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC168 + i + j] = OpC168;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC170 + i + j] = OpC170;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC178 + i] = OpC178;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC179 + i] = OpC179;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC15F + i] = OpC15F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC167 + i] = OpC167;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC190 + i + j] = OpC190;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC198 + i + j] = OpC198;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC1A0 + i + j] = OpC1A0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC1A8 + i + j] = OpC1A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC1B0 + i + j] = OpC1B0;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC1B8 + i] = OpC1B8;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC1B9 + i] = OpC1B9;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC19F + i] = OpC19F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC1A7 + i] = OpC1A7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC100 + i + j] = OpC100;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0xC108 + i + j] = OpC108;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0xC10F + i] = OpC10F;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0xCF08 + i] = OpCF08;
        table[0xCF0F] = OpCF0F;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC0C0 + i + j] = OpC0C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC0D0 + i + j] = OpC0D0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC0D8 + i + j] = OpC0D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC0E0 + i + j] = OpC0E0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC0E8 + i + j] = OpC0E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC0F0 + i + j] = OpC0F0;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC0F8 + i] = OpC0F8;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC0F9 + i] = OpC0F9;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC0FA + i] = OpC0FA;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC0FB + i] = OpC0FB;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC0FC + i] = OpC0FC;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC0DF + i] = OpC0DF;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC0E7 + i] = OpC0E7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC1C0 + i + j] = OpC1C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC1D0 + i + j] = OpC1D0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC1D8 + i + j] = OpC1D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC1E0 + i + j] = OpC1E0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC1E8 + i + j] = OpC1E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC1F0 + i + j] = OpC1F0;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC1F8 + i] = OpC1F8;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC1F9 + i] = OpC1F9;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC1FA + i] = OpC1FA;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC1FB + i] = OpC1FB;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC1FC + i] = OpC1FC;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC1DF + i] = OpC1DF;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xC1E7 + i] = OpC1E7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC140 + i + j] = OpC140;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC148 + i + j] = OpC148;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xC188 + i + j] = OpC188;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD000 + i + j] = OpD000;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD008 + i + j] = OpD008;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD010 + i + j] = OpD010;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD018 + i + j] = OpD018;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD020 + i + j] = OpD020;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD028 + i + j] = OpD028;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD030 + i + j] = OpD030;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD038 + i] = OpD038;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD039 + i] = OpD039;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD03A + i] = OpD03A;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD03B + i] = OpD03B;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD03C + i] = OpD03C;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD01F + i] = OpD01F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD027 + i] = OpD027;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD040 + i + j] = OpD040;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD048 + i + j] = OpD048;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD050 + i + j] = OpD050;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD058 + i + j] = OpD058;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD060 + i + j] = OpD060;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD068 + i + j] = OpD068;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD070 + i + j] = OpD070;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD078 + i] = OpD078;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD079 + i] = OpD079;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD07A + i] = OpD07A;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD07B + i] = OpD07B;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD07C + i] = OpD07C;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD05F + i] = OpD05F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD067 + i] = OpD067;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD080 + i + j] = OpD080;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD088 + i + j] = OpD088;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD090 + i + j] = OpD090;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD098 + i + j] = OpD098;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD0A0 + i + j] = OpD0A0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD0A8 + i + j] = OpD0A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD0B0 + i + j] = OpD0B0;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD0B8 + i] = OpD0B8;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD0B9 + i] = OpD0B9;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD0BA + i] = OpD0BA;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD0BB + i] = OpD0BB;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD0BC + i] = OpD0BC;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD09F + i] = OpD09F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD0A7 + i] = OpD0A7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD110 + i + j] = OpD110;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD118 + i + j] = OpD118;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD120 + i + j] = OpD120;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD128 + i + j] = OpD128;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD130 + i + j] = OpD130;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD138 + i] = OpD138;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD139 + i] = OpD139;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD11F + i] = OpD11F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD127 + i] = OpD127;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD150 + i + j] = OpD150;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD158 + i + j] = OpD158;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD160 + i + j] = OpD160;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD168 + i + j] = OpD168;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD170 + i + j] = OpD170;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD178 + i] = OpD178;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD179 + i] = OpD179;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD15F + i] = OpD15F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD167 + i] = OpD167;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD190 + i + j] = OpD190;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD198 + i + j] = OpD198;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD1A0 + i + j] = OpD1A0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD1A8 + i + j] = OpD1A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD1B0 + i + j] = OpD1B0;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD1B8 + i] = OpD1B8;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD1B9 + i] = OpD1B9;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD19F + i] = OpD19F;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD1A7 + i] = OpD1A7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD100 + i + j] = OpD100;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD140 + i + j] = OpD140;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD180 + i + j] = OpD180;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0xD108 + i + j] = OpD108;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0xD148 + i + j] = OpD148;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0C00; j += 0x0200)
                table[0xD188 + i + j] = OpD188;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0xD10F + i] = OpD10F;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0xD14F + i] = OpD14F;
        for (int i = 0x0000; i <= 0x0C00; i += 0x0200)
            table[0xD18F + i] = OpD18F;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0xDF08 + i] = OpDF08;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0xDF48 + i] = OpDF48;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0xDF88 + i] = OpDF88;
        table[0xDF0F] = OpDF0F;
        table[0xDF4F] = OpDF4F;
        table[0xDF8F] = OpDF8F;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD0C0 + i + j] = OpD0C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD0C8 + i + j] = OpD0C8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD0D0 + i + j] = OpD0D0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD0D8 + i + j] = OpD0D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD0E0 + i + j] = OpD0E0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD0E8 + i + j] = OpD0E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD0F0 + i + j] = OpD0F0;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD0F8 + i] = OpD0F8;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD0F9 + i] = OpD0F9;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD0FA + i] = OpD0FA;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD0FB + i] = OpD0FB;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD0FC + i] = OpD0FC;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD0DF + i] = OpD0DF;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD0E7 + i] = OpD0E7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD1C0 + i + j] = OpD1C0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD1C8 + i + j] = OpD1C8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD1D0 + i + j] = OpD1D0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD1D8 + i + j] = OpD1D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD1E0 + i + j] = OpD1E0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD1E8 + i + j] = OpD1E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xD1F0 + i + j] = OpD1F0;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD1F8 + i] = OpD1F8;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD1F9 + i] = OpD1F9;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD1FA + i] = OpD1FA;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD1FB + i] = OpD1FB;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD1FC + i] = OpD1FC;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD1DF + i] = OpD1DF;
        for (int i = 0x0000; i <= 0x0E00; i += 0x0200)
            table[0xD1E7 + i] = OpD1E7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE000 + i + j] = OpE000;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE040 + i + j] = OpE040;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE080 + i + j] = OpE080;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE008 + i + j] = OpE008;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE048 + i + j] = OpE048;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE088 + i + j] = OpE088;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE010 + i + j] = OpE010;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE050 + i + j] = OpE050;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE090 + i + j] = OpE090;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE018 + i + j] = OpE018;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE058 + i + j] = OpE058;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE098 + i + j] = OpE098;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE100 + i + j] = OpE100;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE140 + i + j] = OpE140;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE180 + i + j] = OpE180;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE108 + i + j] = OpE108;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE148 + i + j] = OpE148;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE188 + i + j] = OpE188;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE110 + i + j] = OpE110;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE150 + i + j] = OpE150;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE190 + i + j] = OpE190;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE118 + i + j] = OpE118;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE158 + i + j] = OpE158;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE198 + i + j] = OpE198;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE020 + i + j] = OpE020;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE060 + i + j] = OpE060;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE0A0 + i + j] = OpE0A0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE028 + i + j] = OpE028;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE068 + i + j] = OpE068;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE0A8 + i + j] = OpE0A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE030 + i + j] = OpE030;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE070 + i + j] = OpE070;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE0B0 + i + j] = OpE0B0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE038 + i + j] = OpE038;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE078 + i + j] = OpE078;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE0B8 + i + j] = OpE0B8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE120 + i + j] = OpE120;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE160 + i + j] = OpE160;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE1A0 + i + j] = OpE1A0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE128 + i + j] = OpE128;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE168 + i + j] = OpE168;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE1A8 + i + j] = OpE1A8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE130 + i + j] = OpE130;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE170 + i + j] = OpE170;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE1B0 + i + j] = OpE1B0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE138 + i + j] = OpE138;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE178 + i + j] = OpE178;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            for (int j = 0x0000; j <= 0x0E00; j += 0x0200)
                table[0xE1B8 + i + j] = OpE1B8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0xE0D0 + i] = OpE0D0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0xE0D8 + i] = OpE0D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0xE0E0 + i] = OpE0E0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0xE0E8 + i] = OpE0E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0xE0F0 + i] = OpE0F0;
        table[0xE0F8] = OpE0F8;
        table[0xE0F9] = OpE0F9;
        table[0xE0DF] = OpE0DF;
        table[0xE0E7] = OpE0E7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0xE2D0 + i] = OpE2D0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0xE2D8 + i] = OpE2D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0xE2E0 + i] = OpE2E0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0xE2E8 + i] = OpE2E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0xE2F0 + i] = OpE2F0;
        table[0xE2F8] = OpE2F8;
        table[0xE2F9] = OpE2F9;
        table[0xE2DF] = OpE2DF;
        table[0xE2E7] = OpE2E7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0xE4D0 + i] = OpE4D0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0xE4D8 + i] = OpE4D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0xE4E0 + i] = OpE4E0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0xE4E8 + i] = OpE4E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0xE4F0 + i] = OpE4F0;
        table[0xE4F8] = OpE4F8;
        table[0xE4F9] = OpE4F9;
        table[0xE4DF] = OpE4DF;
        table[0xE4E7] = OpE4E7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0xE6D0 + i] = OpE6D0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0xE6D8 + i] = OpE6D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0xE6E0 + i] = OpE6E0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0xE6E8 + i] = OpE6E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0xE6F0 + i] = OpE6F0;
        table[0xE6F8] = OpE6F8;
        table[0xE6F9] = OpE6F9;
        table[0xE6DF] = OpE6DF;
        table[0xE6E7] = OpE6E7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0xE1D0 + i] = OpE1D0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0xE1D8 + i] = OpE1D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0xE1E0 + i] = OpE1E0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0xE1E8 + i] = OpE1E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0xE1F0 + i] = OpE1F0;
        table[0xE1F8] = OpE1F8;
        table[0xE1F9] = OpE1F9;
        table[0xE1DF] = OpE1DF;
        table[0xE1E7] = OpE1E7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0xE3D0 + i] = OpE3D0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0xE3D8 + i] = OpE3D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0xE3E0 + i] = OpE3E0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0xE3E8 + i] = OpE3E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0xE3F0 + i] = OpE3F0;
        table[0xE3F8] = OpE3F8;
        table[0xE3F9] = OpE3F9;
        table[0xE3DF] = OpE3DF;
        table[0xE3E7] = OpE3E7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0xE5D0 + i] = OpE5D0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0xE5D8 + i] = OpE5D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0xE5E0 + i] = OpE5E0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0xE5E8 + i] = OpE5E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0xE5F0 + i] = OpE5F0;
        table[0xE5F8] = OpE5F8;
        table[0xE5F9] = OpE5F9;
        table[0xE5DF] = OpE5DF;
        table[0xE5E7] = OpE5E7;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0xE7D0 + i] = OpE7D0;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0xE7D8 + i] = OpE7D8;
        for (int i = 0x0000; i <= 0x0006; i += 0x0001)
            table[0xE7E0 + i] = OpE7E0;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0xE7E8 + i] = OpE7E8;
        for (int i = 0x0000; i <= 0x0007; i += 0x0001)
            table[0xE7F0 + i] = OpE7F0;
        table[0xE7F8] = OpE7F8;
        table[0xE7F9] = OpE7F9;
        table[0xE7DF] = OpE7DF;
        table[0xE7E7] = OpE7E7;

        return table;
    }
}
