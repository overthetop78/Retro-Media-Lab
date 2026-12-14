using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static class DreamcastMapleParaPara
{
    private const uint ButtonC = 1u << 0;
    private const uint ButtonB = 1u << 1;
    private const uint ButtonA = 1u << 2;
    private const uint ButtonStart = 1u << 3;
    private const uint DpadLeft = 1u << 6;
    private const uint DpadRight = 1u << 7;
    private const uint ButtonY = 1u << 9;
    private const uint ButtonX = 1u << 10;
    private const uint ButtonReload = 1u << 16;

    private const ushort Start = 1 << 0;
    private const ushort Left = 1 << 1;
    private const ushort Select = 1 << 2;
    private const ushort Right = 1 << 3;
    private const ushort ArrowUpperLeft = 1 << 9;
    private const ushort ArrowUp = 1 << 10;
    private const ushort ArrowLeft = 1 << 11;
    private const ushort ArrowUpperRight = 1 << 12;
    private const ushort ArrowRight = 1 << 15;

    private static ushort Unshift(uint value)
    {
        ushort result = 0;
        for (int input = 1, output = 0; input < 32; input += 2, output++)
        {
            if ((value & (1u << input)) != 0)
                result |= (ushort)(1 << output);
        }
        return result;
    }

    private static ushort GetState(int player)
    {
        ushort result = 0;
        uint keys = MapleMachine.ReadControllerInput(player).Keys;
        if ((keys & ButtonStart) != 0)
            result |= Start;
        if ((keys & DpadLeft) != 0)
            result |= Left;
        if ((keys & ButtonReload) != 0)
            result |= Select;
        if ((keys & DpadRight) != 0)
            result |= Right;
        if ((keys & ButtonA) != 0)
            result |= ArrowLeft;
        if ((keys & ButtonB) != 0)
            result |= ArrowUpperLeft;
        if ((keys & ButtonX) != 0)
            result |= ArrowUp;
        if ((keys & ButtonY) != 0)
            result |= ArrowUpperRight;
        if ((keys & ButtonC) != 0)
            result |= ArrowRight;
        return result;
    }

    internal static int Reply(int player, ReadOnlySpan<uint> input, Span<uint> output)
    {
        if (input.IsEmpty || (input[0] != 0x08000000 && input.Length < 2))
        {
            output[0] = uint.MaxValue;
            return sizeof(uint);
        }

        int outputLength;
        if (input[0] == 0x08000000)
        {
            output[0] = 0x80888888;
            Span<byte> name = MemoryMarshal.AsBytes(output.Slice(1, 6));
            name.Clear();
            "Flycast DreamParaPara"u8.CopyTo(name);
            outputLength = 4 + 24;
        }
        else
        {
            uint state = (ushort)~GetState(player);
            byte method = (byte)((Unshift(input[0]) >> 11) & 3);
            uint value14 = (byte)Unshift(input[0]);
            uint value18 = Unshift(input[1]);
            uint key0 = value18 & 0xff;
            uint key1 = value18 >> 8;
            uint checksum = 0;
            output[0] = 0;
            output[1] = 0;

            switch (method)
            {
                case 0:
                    output[1] |= ((state & 0xff) ^ key1) << 24;
                    output[0] |= (((state >> 8) & 0xff) ^ key0) << 8;
                    output[1] |= (((state >> 16) & 0xff) ^ key1) << 16;
                    output[0] |= (((state >> 24) & 0xff) ^ key0) << 16;
                    checksum |= (value14 & 0xf) << 4;
                    checksum |= value14 >> 4;
                    checksum ^= key0;
                    checksum |= (value18 & 0xff & key1 & 0xf8) << 5;
                    output[0] |= (checksum & 0x1f00) << 16;
                    output[0] |= checksum & 0x00ff;
                    break;

                case 1:
                    output[1] |= (state & 0xff) << 8;
                    output[1] |= (((state >> 8) & 0xff) ^ key1) << 16;
                    output[1] |= ((state >> 16) & 0xff) ^ key0;
                    output[1] |= ((state >> 24) & 0xff) << 24;
                    checksum |= value14 ^ key1;
                    checksum |= ((value14 | key0) & 0x1f) << 8;
                    output[0] |= (checksum & 0x1f00) << 16;
                    output[0] |= checksum & 0x00ff;
                    break;

                case 2:
                    output[1] |= ((state & 0xff) ^ key1) << 24;
                    output[1] |= (((state >> 8) & 0xff) ^ key1) << 8;
                    output[1] |= ((state >> 16) & 0xff) << 16;
                    output[0] |= ((state >> 24) & 0xff) ^ key0;
                    checksum |= (value14 & 0xc0) >> 6;
                    checksum |= (value14 & 0x3f) << 2;
                    checksum |= (value18 & 0x7c) << 6;
                    output[0] |= (checksum & 0x1f00) << 16;
                    output[1] |= checksum & 0x00ff;
                    break;

                case 3:
                    output[1] |= (state & 0xff) << 8;
                    output[1] |= ((state >> 8) & 0xff) ^ key0;
                    output[0] |= ((state >> 16) & 0xff) << 16;
                    output[1] |= (((state >> 24) & 0xff) ^ key1) << 24;
                    checksum |= ~key1 & 0xff;
                    checksum |= ((key0 ^ value14) & 0x1f) << 8;
                    output[0] |= (checksum & 0x1f00) << 16;
                    output[1] |= (checksum & 0x00ff) << 16;
                    break;
            }
            outputLength = 8;
        }

        return outputLength;
    }
}
