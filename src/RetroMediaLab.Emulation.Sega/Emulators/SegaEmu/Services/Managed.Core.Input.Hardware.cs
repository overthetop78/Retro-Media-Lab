using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;
using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

internal sealed partial class ManagedCore
{
    private void osd_input_update_internal_bitmasks()
    {
        unchecked
        {
            int i = default;
            int player = 0;
            uint temp = default;
            short ret = ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(1)), unchecked((uint)(0)), unchecked((uint)(256)));
            for (i = 0; (i < 8); i++) {
            temp = unchecked((uint)(0));
            if (TryUpdateDeviceCommands(i, player, out ushort mappedButtons))
            {
                input_pad[i] = mappedButtons;
                player++;
                ret = ReadEmulatedInput((uint)player, 1, 0, 256);
                continue;
            }
            switch ((SegaInputDeviceType)input_dev[(int)(i)]) {
            case SegaInputDeviceType.Pad6Buttons:
            if (((unchecked((int)(ret)) & (1 << 10)) != 0)) temp |= unchecked((uint)(1024));
            if (((unchecked((int)(ret)) & (1 << 9)) != 0)) temp |= unchecked((uint)(512));
            if (((unchecked((int)(ret)) & (1 << 11)) != 0)) temp |= unchecked((uint)(256));
            if (((unchecked((int)(ret)) & (1 << 2)) != 0)) temp |= unchecked((uint)(2048));
            goto case SegaInputDeviceType.Pad3Buttons;
            case SegaInputDeviceType.Pad3Buttons:
            if (((unchecked((int)(ret)) & (1 << 1)) != 0)) temp |= unchecked((uint)(64));
            goto case SegaInputDeviceType.Pad2Buttons;
            case SegaInputDeviceType.Pad2Buttons:
            if (((unchecked((int)(ret)) & (1 << 0)) != 0)) temp |= unchecked((uint)(16));
            if (((unchecked((int)(ret)) & (1 << 8)) != 0)) temp |= unchecked((uint)(32));
            if (((unchecked((int)(ret)) & (1 << 3)) != 0)) temp |= unchecked((uint)(128));
            if (((unchecked((int)(ret)) & (1 << 4)) != 0)) temp |= unchecked((uint)(1));
            if (((unchecked((int)(ret)) & (1 << 5)) != 0)) temp |= unchecked((uint)(2));
            if (((unchecked((int)(ret)) & (1 << 6)) != 0)) temp |= unchecked((uint)(4));
            if (((unchecked((int)(ret)) & (1 << 7)) != 0)) temp |= unchecked((uint)(8));
            player++;
            ret = ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(1)), unchecked((uint)(0)), unchecked((uint)(256)));
            break;
            case SegaInputDeviceType.Mouse:
            new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(0)] = ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(2)), unchecked((uint)(0)), unchecked((uint)(0)));
            if ((invert_mouse != 0)) new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(1)] = ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(2)), unchecked((uint)(0)), unchecked((uint)(1))); else new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(1)] = unchecked((short)((-unchecked((int)(ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(2)), unchecked((uint)(0)), unchecked((uint)(1))))))));
            if ((unchecked((int)(new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(0)])) < (-255))) new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(0)] = unchecked((short)((-255))); else if ((unchecked((int)(new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(0)])) > 255)) new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(0)] = unchecked((short)(255));
            if ((unchecked((int)(new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(1)])) < (-255))) new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(1)] = unchecked((short)((-255))); else if ((unchecked((int)(new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(1)])) > 255)) new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(1)] = unchecked((short)(255));
            if ((ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(2)), unchecked((uint)(0)), unchecked((uint)(2))) != 0)) temp |= unchecked((uint)(16));
            if ((ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(2)), unchecked((uint)(0)), unchecked((uint)(3))) != 0)) temp |= unchecked((uint)(32));
            if ((ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(2)), unchecked((uint)(0)), unchecked((uint)(5))) != 0)) temp |= unchecked((uint)(64));
            if ((ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(2)), unchecked((uint)(0)), unchecked((uint)(6))) != 0)) temp |= unchecked((uint)(128));
            player++;
            ret = ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(1)), unchecked((uint)(0)), unchecked((uint)(256)));
            break;
            case SegaInputDeviceType.LightGun:
            if ((retro_gun_mode == 0)) {
            int touch_count = default;
            new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(0)] = unchecked((short)((((unchecked((int)(ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(6)), unchecked((uint)(0)), unchecked((uint)(0))))) + 32767) * viewport_w) / 65534)));
            new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(1)] = unchecked((short)((((unchecked((int)(ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(6)), unchecked((uint)(0)), unchecked((uint)(1))))) + 32767) * viewport_h) / 65534)));
            if ((ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(6)), unchecked((uint)(0)), unchecked((uint)(2))) != 0)) temp |= unchecked((uint)(64));
            touch_count = unchecked((int)(ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(6)), unchecked((uint)(0)), unchecked((uint)(3)))));
            if ((touch_count == 2)) temp |= unchecked((uint)(16)); else if ((touch_count == 3)) temp |= unchecked((uint)(128)); else if ((touch_count == 4)) temp |= unchecked((uint)(32));
            } else {
            if ((ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(4)), unchecked((uint)(0)), unchecked((uint)(15))) != 0)) {
            new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(0)] = unchecked((short)((-1000)));
            new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(1)] = unchecked((short)((-1000)));
            } else {
            new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(0)] = unchecked((short)((((unchecked((int)(ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(4)), unchecked((uint)(0)), unchecked((uint)(13))))) + 32767) * viewport_w) / 65534)));
            new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(1)] = unchecked((short)((((unchecked((int)(ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(4)), unchecked((uint)(0)), unchecked((uint)(14))))) + 32767) * viewport_h) / 65534)));
            }
            if ((ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(4)), unchecked((uint)(0)), unchecked((uint)(2))) != 0)) temp |= unchecked((uint)(64));
            if ((ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(4)), unchecked((uint)(0)), unchecked((uint)(3))) != 0)) temp |= unchecked((uint)(16));
            if ((ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(4)), unchecked((uint)(0)), unchecked((uint)(4))) != 0)) temp |= unchecked((uint)(32));
            if ((ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(4)), unchecked((uint)(0)), unchecked((uint)(6))) != 0)) temp |= unchecked((uint)(128));
            }
            player++;
            ret = ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(1)), unchecked((uint)(0)), unchecked((uint)(256)));
            break;
            case SegaInputDeviceType.Paddle:
            new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(0)] = unchecked((short)(((unchecked((int)(ReadPointingAxis(player, 0u))) + 32768) >> 8)));
            if (((unchecked((int)(ret)) & (1 << 0)) != 0)) temp |= unchecked((uint)(16));
            if (((unchecked((int)(ret)) & (1 << 3)) != 0)) temp |= unchecked((uint)(128));
            player++;
            ret = ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(1)), unchecked((uint)(0)), unchecked((uint)(256)));
            break;
            case SegaInputDeviceType.SportsPad:
            UpdateSportsPad(i, ReadTrackballDelta(player, 0), ReadTrackballDelta(player, 1));
            if (((unchecked((int)(ret)) & (1 << 0)) != 0)) temp |= unchecked((uint)(16));
            if (((unchecked((int)(ret)) & (1 << 8)) != 0)) temp |= unchecked((uint)(32));
            if (((unchecked((int)(ret)) & (1 << 3)) != 0)) temp |= unchecked((uint)(128));
            player++;
            ret = ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(1)), unchecked((uint)(0)), unchecked((uint)(256)));
            break;
            case SegaInputDeviceType.Pico:
            new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(0)] = unchecked((short)((60 + (((unchecked((int)(ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(6)), unchecked((uint)(0)), unchecked((uint)(0))))) + 32767) * (380 - 60)) / 65534))));
            new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(1)] = unchecked((short)((508 + (((unchecked((int)(ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(6)), unchecked((uint)(0)), unchecked((uint)(1))))) + 32767) * (759 - 508)) / 65534))));
            if ((ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(2)), unchecked((uint)(0)), unchecked((uint)(2))) != 0)) temp |= unchecked((uint)(128));
            if ((ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(2)), unchecked((uint)(0)), unchecked((uint)(3))) != 0)) temp |= unchecked((uint)(16));
            if ((ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(2)), unchecked((uint)(0)), unchecked((uint)(4))) != 0)) pico_current = unchecked((byte)(((unchecked((int)(pico_current)) - 1) & 7)));
            if ((ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(2)), unchecked((uint)(0)), unchecked((uint)(5))) != 0)) pico_current = unchecked((byte)(((unchecked((int)(pico_current)) + 1) & 7)));
            if (((unchecked((int)(ret)) & (1 << 4)) != 0)) temp |= unchecked((uint)(1));
            if (((unchecked((int)(ret)) & (1 << 5)) != 0)) temp |= unchecked((uint)(2));
            if (((unchecked((int)(ret)) & (1 << 6)) != 0)) temp |= unchecked((uint)(4));
            if (((unchecked((int)(ret)) & (1 << 7)) != 0)) temp |= unchecked((uint)(8));
            player++;
            ret = ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(1)), unchecked((uint)(0)), unchecked((uint)(256)));
            break;
            case SegaInputDeviceType.TerebiOekaki:
            new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(0)] = unchecked((short)((((unchecked((int)(ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(6)), unchecked((uint)(0)), unchecked((uint)(0))))) + 32767) * 250) / 65534)));
            new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(1)] = unchecked((short)((((unchecked((int)(ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(6)), unchecked((uint)(0)), unchecked((uint)(1))))) + 32767) * 250) / 65534)));
            if ((ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(2)), unchecked((uint)(0)), unchecked((uint)(2))) != 0)) temp |= unchecked((uint)(16));
            if ((ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(2)), unchecked((uint)(0)), unchecked((uint)(6))) != 0)) temp |= unchecked((uint)(128));
            player++;
            ret = ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(1)), unchecked((uint)(0)), unchecked((uint)(256)));
            break;
            case SegaInputDeviceType.GraphicBoard:
            new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(0)] = unchecked((short)((((unchecked((int)(ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(6)), unchecked((uint)(0)), unchecked((uint)(0))))) + 32767) * 255) / 65534)));
            new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(1)] = unchecked((short)((((unchecked((int)(ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(6)), unchecked((uint)(0)), unchecked((uint)(1))))) + 32767) * 255) / 65534)));
            if ((ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(2)), unchecked((uint)(0)), unchecked((uint)(2))) != 0)) temp |= unchecked((uint)(4));
            if ((ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(2)), unchecked((uint)(0)), unchecked((uint)(6))) != 0)) temp |= unchecked((uint)(2));
            if ((ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(2)), unchecked((uint)(0)), unchecked((uint)(3))) != 0)) temp |= unchecked((uint)(1));
            player++;
            ret = ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(1)), unchecked((uint)(0)), unchecked((uint)(256)));
            break;
            case SegaInputDeviceType.Xe1Ap:
            {
            input_analog[(i + 1) * 2] = ReadXe1ApThrottle(player);
            new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(0)] = unchecked((short)(((unchecked((int)(ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(5)), unchecked((uint)(0)), unchecked((uint)(0))))) + 32768) >> 8)));
            new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(1)] = unchecked((short)(((unchecked((int)(ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(5)), unchecked((uint)(0)), unchecked((uint)(1))))) + 32768) >> 8)));
            if (((unchecked((int)(ret)) & (1 << 11)) != 0)) temp |= unchecked((uint)(512));
            if (((unchecked((int)(ret)) & (1 << 13)) != 0)) temp |= unchecked((uint)(256));
            if (((unchecked((int)(ret)) & (1 << 10)) != 0)) temp |= unchecked((uint)(32));
            if (((unchecked((int)(ret)) & (1 << 12)) != 0)) temp |= unchecked((uint)(16));
            if (((unchecked((int)(ret)) & (1 << 1)) != 0)) temp |= unchecked((uint)(8192));
            if (((unchecked((int)(ret)) & (1 << 0)) != 0)) temp |= unchecked((uint)(4096));
            if (((unchecked((int)(ret)) & (1 << 2)) != 0)) temp |= unchecked((uint)(1024));
            if (((unchecked((int)(ret)) & (1 << 3)) != 0)) temp |= unchecked((uint)(2048));
            player++;
            ret = ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(1)), unchecked((uint)(0)), unchecked((uint)(256)));
            break;
            }
            case SegaInputDeviceType.Smash:
            {
            int pressed = default;
            if ((retro_gun_mode == 0)) {
            pressed = unchecked((int)(ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(6)), unchecked((uint)(0)), unchecked((uint)(2)))));
            new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(0)] = unchecked((short)((((unchecked((int)(ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(6)), unchecked((uint)(0)), unchecked((uint)(0))))) + 32767) * viewport_w) / 65534)));
            new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(1)] = unchecked((short)((((unchecked((int)(ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(6)), unchecked((uint)(0)), unchecked((uint)(1))))) + 32767) * viewport_h) / 65534)));
            } else {
            pressed = unchecked((int)(ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(4)), unchecked((uint)(0)), unchecked((uint)(2)))));
            if ((ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(4)), unchecked((uint)(0)), unchecked((uint)(15))) != 0)) {
            new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(0)] = (new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(1)] = unchecked((short)((-1))));
            } else {
            new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(0)] = unchecked((short)((((unchecked((int)(ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(4)), unchecked((uint)(0)), unchecked((uint)(13))))) + 32767) * viewport_w) / 65534)));
            new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(1)] = unchecked((short)((((unchecked((int)(ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(4)), unchecked((uint)(0)), unchecked((uint)(14))))) + 32767) * viewport_h) / 65534)));
            }
            }
            temp = unchecked((uint)(0));
            if ((pressed != 0)) {
            int x = unchecked((int)(new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(0)]));
            int y = (unchecked((int)(new ArrayPointer<short>(input_analog, (int)(i) * 2)[(int)(1)])) - (viewport_h / 2));
            if ((y < (viewport_h / 6))) {
            if ((x < (viewport_w / 3))) temp = unchecked((uint)(4)); else if ((x < ((2 * viewport_w) / 3))) temp = unchecked((uint)(2)); else temp = unchecked((uint)(1));
            } else if ((y < ((2 * viewport_h) / 6))) {
            if ((x < (viewport_w / 3))) temp = unchecked((uint)(32)); else if ((x < ((2 * viewport_w) / 3))) temp = unchecked((uint)(16)); else temp = unchecked((uint)(8));
            } else if ((y < (viewport_h / 2))) {
            if ((x < (viewport_w / 3))) temp = unchecked((uint)(256)); else if ((x < ((2 * viewport_w) / 3))) temp = unchecked((uint)(128)); else temp = unchecked((uint)(64));
            }
            }
            player++;
            ret = ReadEmulatedInput(unchecked((uint)(player)), unchecked((uint)(1)), unchecked((uint)(0)), unchecked((uint)(256)));
            break;
            }
            default:
            break;
            }
            input_pad[(int)(i)] = unchecked((ushort)(temp));
            }
        }
    }
}
