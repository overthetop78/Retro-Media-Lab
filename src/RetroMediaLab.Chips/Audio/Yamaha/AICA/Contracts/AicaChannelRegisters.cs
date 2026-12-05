using System.Diagnostics;
using System.Runtime.InteropServices;
#if CLIP_WARN
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
#endif

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class AicaSoundGenerator
{
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct ChannelCommonData
    {
        private uint _word0;
        private uint _word1;
        private uint _word2;
        private uint _word3;
        private uint _word4;
        private uint _word5;
        private uint _word6;
        private uint _word7;
        private uint _word8;
        private uint _word9;
        private uint _word10;
        private uint _word11;
        private uint _word12;
        private uint _word13;
        private uint _word14;
        private uint _word15;
        private uint _word16;
        private uint _word17;

        internal uint SA_hi
        {
            readonly get => (_word0 >> 0) & 0x7fu;
            set => _word0 = (_word0 & ~(0x7fu << 0)) | ((value & 0x7fu) << 0);
        }

        internal uint PCMS
        {
            readonly get => (_word0 >> 7) & 0x3u;
            set => _word0 = (_word0 & ~(0x3u << 7)) | ((value & 0x3u) << 7);
        }

        internal uint LPCTL
        {
            readonly get => (_word0 >> 9) & 0x1u;
            set => _word0 = (_word0 & ~(0x1u << 9)) | ((value & 0x1u) << 9);
        }

        internal uint SSCTL
        {
            readonly get => (_word0 >> 10) & 0x1u;
            set => _word0 = (_word0 & ~(0x1u << 10)) | ((value & 0x1u) << 10);
        }

        internal uint KYONB
        {
            readonly get => (_word0 >> 14) & 0x1u;
            set => _word0 = (_word0 & ~(0x1u << 14)) | ((value & 0x1u) << 14);
        }

        internal uint KYONEX
        {
            readonly get => (_word0 >> 15) & 0x1u;
            set => _word0 = (_word0 & ~(0x1u << 15)) | ((value & 0x1u) << 15);
        }

        internal uint SA_low
        {
            readonly get => (_word1 >> 0) & 0xffffu;
            set => _word1 = (_word1 & ~(0xffffu << 0)) | ((value & 0xffffu) << 0);
        }

        internal uint LSA
        {
            readonly get => (_word2 >> 0) & 0xffffu;
            set => _word2 = (_word2 & ~(0xffffu << 0)) | ((value & 0xffffu) << 0);
        }

        internal uint LEA
        {
            readonly get => (_word3 >> 0) & 0xffffu;
            set => _word3 = (_word3 & ~(0xffffu << 0)) | ((value & 0xffffu) << 0);
        }

        internal uint AR
        {
            readonly get => (_word4 >> 0) & 0x1fu;
            set => _word4 = (_word4 & ~(0x1fu << 0)) | ((value & 0x1fu) << 0);
        }

        internal uint D1R
        {
            readonly get => (_word4 >> 6) & 0x1fu;
            set => _word4 = (_word4 & ~(0x1fu << 6)) | ((value & 0x1fu) << 6);
        }

        internal uint D2R
        {
            readonly get => (_word4 >> 11) & 0x1fu;
            set => _word4 = (_word4 & ~(0x1fu << 11)) | ((value & 0x1fu) << 11);
        }

        internal uint RR
        {
            readonly get => (_word5 >> 0) & 0x1fu;
            set => _word5 = (_word5 & ~(0x1fu << 0)) | ((value & 0x1fu) << 0);
        }

        internal uint DL
        {
            readonly get => (_word5 >> 5) & 0x1fu;
            set => _word5 = (_word5 & ~(0x1fu << 5)) | ((value & 0x1fu) << 5);
        }

        internal uint KRS
        {
            readonly get => (_word5 >> 10) & 0xfu;
            set => _word5 = (_word5 & ~(0xfu << 10)) | ((value & 0xfu) << 10);
        }

        internal uint LPSLNK
        {
            readonly get => (_word5 >> 14) & 0x1u;
            set => _word5 = (_word5 & ~(0x1u << 14)) | ((value & 0x1u) << 14);
        }

        internal uint FNS
        {
            readonly get => (_word6 >> 0) & 0x3ffu;
            set => _word6 = (_word6 & ~(0x3ffu << 0)) | ((value & 0x3ffu) << 0);
        }

        internal uint OCT
        {
            readonly get => (_word6 >> 11) & 0xfu;
            set => _word6 = (_word6 & ~(0xfu << 11)) | ((value & 0xfu) << 11);
        }

        internal uint ALFOS
        {
            readonly get => (_word7 >> 0) & 0x7u;
            set => _word7 = (_word7 & ~(0x7u << 0)) | ((value & 0x7u) << 0);
        }

        internal uint ALFOWS
        {
            readonly get => (_word7 >> 3) & 0x3u;
            set => _word7 = (_word7 & ~(0x3u << 3)) | ((value & 0x3u) << 3);
        }

        internal uint PLFOS
        {
            readonly get => (_word7 >> 5) & 0x7u;
            set => _word7 = (_word7 & ~(0x7u << 5)) | ((value & 0x7u) << 5);
        }

        internal uint PLFOWS
        {
            readonly get => (_word7 >> 8) & 0x3u;
            set => _word7 = (_word7 & ~(0x3u << 8)) | ((value & 0x3u) << 8);
        }

        internal uint LFOF
        {
            readonly get => (_word7 >> 10) & 0x1fu;
            set => _word7 = (_word7 & ~(0x1fu << 10)) | ((value & 0x1fu) << 10);
        }

        internal uint LFORE
        {
            readonly get => (_word7 >> 15) & 0x1u;
            set => _word7 = (_word7 & ~(0x1u << 15)) | ((value & 0x1u) << 15);
        }

        internal uint ISEL
        {
            readonly get => (_word8 >> 0) & 0xfu;
            set => _word8 = (_word8 & ~(0xfu << 0)) | ((value & 0xfu) << 0);
        }

        internal uint IMXL
        {
            readonly get => (_word8 >> 4) & 0xfu;
            set => _word8 = (_word8 & ~(0xfu << 4)) | ((value & 0xfu) << 4);
        }

        internal uint DIPAN
        {
            readonly get => (_word9 >> 0) & 0x1fu;
            set => _word9 = (_word9 & ~(0x1fu << 0)) | ((value & 0x1fu) << 0);
        }

        internal uint DISDL
        {
            readonly get => (_word9 >> 8) & 0xfu;
            set => _word9 = (_word9 & ~(0xfu << 8)) | ((value & 0xfu) << 8);
        }

        internal uint Q
        {
            readonly get => (_word10 >> 0) & 0x1fu;
            set => _word10 = (_word10 & ~(0x1fu << 0)) | ((value & 0x1fu) << 0);
        }

        internal uint LPOFF
        {
            readonly get => (_word10 >> 5) & 0x1u;
            set => _word10 = (_word10 & ~(0x1u << 5)) | ((value & 0x1u) << 5);
        }

        internal uint VOFF
        {
            readonly get => (_word10 >> 6) & 0x1u;
            set => _word10 = (_word10 & ~(0x1u << 6)) | ((value & 0x1u) << 6);
        }

        internal uint TL
        {
            readonly get => (_word10 >> 8) & 0xffu;
            set => _word10 = (_word10 & ~(0xffu << 8)) | ((value & 0xffu) << 8);
        }

        internal uint FLV0
        {
            readonly get => (_word11 >> 0) & 0x1fffu;
            set => _word11 = (_word11 & ~(0x1fffu << 0)) | ((value & 0x1fffu) << 0);
        }

        internal uint FLV1
        {
            readonly get => (_word12 >> 0) & 0x1fffu;
            set => _word12 = (_word12 & ~(0x1fffu << 0)) | ((value & 0x1fffu) << 0);
        }

        internal uint FLV2
        {
            readonly get => (_word13 >> 0) & 0x1fffu;
            set => _word13 = (_word13 & ~(0x1fffu << 0)) | ((value & 0x1fffu) << 0);
        }

        internal uint FLV3
        {
            readonly get => (_word14 >> 0) & 0x1fffu;
            set => _word14 = (_word14 & ~(0x1fffu << 0)) | ((value & 0x1fffu) << 0);
        }

        internal uint FLV4
        {
            readonly get => (_word15 >> 0) & 0x1fffu;
            set => _word15 = (_word15 & ~(0x1fffu << 0)) | ((value & 0x1fffu) << 0);
        }

        internal uint FD1R
        {
            readonly get => (_word16 >> 0) & 0x1fu;
            set => _word16 = (_word16 & ~(0x1fu << 0)) | ((value & 0x1fu) << 0);
        }

        internal uint FAR
        {
            readonly get => (_word16 >> 8) & 0x1fu;
            set => _word16 = (_word16 & ~(0x1fu << 8)) | ((value & 0x1fu) << 8);
        }

        internal uint FRR
        {
            readonly get => (_word17 >> 0) & 0x1fu;
            set => _word17 = (_word17 & ~(0x1fu << 0)) | ((value & 0x1fu) << 0);
        }

        internal uint FD2R
        {
            readonly get => (_word17 >> 8) & 0x1fu;
            set => _word17 = (_word17 & ~(0x1fu << 8)) | ((value & 0x1fu) << 8);
        }
    }
}
