using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.NEC.Holly;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleProtocol;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDevices;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;

internal abstract unsafe partial class JvsIoBoard
{

    internal uint HandleJvsMessage(ReadOnlySpan<byte> input, uint inputLength, Span<byte> output)
    {
        byte command = input[0];
        if (command == 0xf0)
            return 0;
        if (command == 0xf1 && (inputLength < 2 || input[1] != _nodeId))
            return 0;

        int length = 0;
        output[length++] = 0xe0;
        output[length++] = 0;
        ref byte packetLength = ref output[length++];

        switch (command)
        {
            case 0xf1:
                output[length++] = 1;
                output[length++] = 1;
                output[length++] = 5;
                Debug.WriteLine($"JVS Node {_nodeId} address assigned");
                break;
            case 0x10:
                output[length++] = 1;
                output[length++] = 1;
                foreach (char value in Id)
                    output[length++] = (byte)value;
                output[length++] = 0;
                break;
            case 0x11:
                output[length++] = 1;
                output[length++] = 1;
                output[length++] = 0x11;
                break;
            case 0x12:
                output[length++] = 1;
                output[length++] = 1;
                output[length++] = 0x20;
                break;
            case 0x13:
                output[length++] = 1;
                output[length++] = 1;
                output[length++] = 0x10;
                break;
            case 0x14:
                output[length++] = 1;
                output[length++] = 1;
                output[length++] = 1;
                output[length++] = (byte)PlayerCount;
                output[length++] = (byte)DigitalInCount;
                output[length++] = 0;
                if (CoinInputCount > 0)
                {
                    output[length++] = 2;
                    output[length++] = (byte)CoinInputCount;
                    output[length++] = 0;
                    output[length++] = 0;
                }
                if (AnalogCount > 0)
                {
                    output[length++] = 3;
                    output[length++] = (byte)AnalogCount;
                    output[length++] = 0x10;
                    output[length++] = 0;
                }
                if (EncoderCount > 0)
                {
                    output[length++] = 4;
                    output[length++] = (byte)EncoderCount;
                    output[length++] = 0;
                    output[length++] = 0;
                }
                if (LightGunCount > 0)
                {
                    output[length++] = 6;
                    output[length++] = 16;
                    output[length++] = 16;
                    output[length++] = (byte)LightGunCount;
                }
                output[length++] = 0x12;
                output[length++] = (byte)OutputCount;
                output[length++] = 0;
                output[length++] = 0;
                output[length++] = 0;
                break;
            case 0x15:
                output[length++] = 1;
                output[length++] = 1;
                break;
            case 0x70:
                Debug.WriteLine($"JVS 0x70: {input[1]:x2} {input[2]:x2} {input[3]:x2} {input[4]:x2}");
                InitInProgress = true;
                output[length++] = 1;
                output[length++] = 1;
                if (input[2] == 3)
                {
                    output[length++] = 0x10;
                    for (int i = 0; i < 16; i++)
                        output[length++] = 0x7f;
                    if (input[4] is 0x10 or 0x11)
                        InitInProgress = false;
                }
                else
                {
                    output[length++] = 2;
                    output[length++] = 3;
                    output[length++] = 1;
                }
                break;
            default:
                if (command is >= 0x20 and <= 0x38 or 0x74)
                {
                    Debug.WriteLine($"JVS Node {_nodeId}:");
                    Span<uint> buttons = stackalloc uint[4];
                    buttons.Clear();
#if LIBRETRO
                    for (int player = 0; player < 4; player++)
                        buttons[player] = ~Parent.Machine.Configuration.InputState[player].Keys;
#else
                    for (int i = 0; i < NaomiButtons.Length; i++)
                        for (int player = 0; player < 4; player++)
                            if ((Parent.Machine.Configuration.InputState[player].Keys & (1u << i)) == 0)
                                buttons[player] |= NaomiButtons[i];
#endif
                    foreach (ref uint button in buttons)
                    {
                        if ((button & (NAOMI_UP_KEY | NAOMI_DOWN_KEY)) == (NAOMI_UP_KEY | NAOMI_DOWN_KEY))
                            button &= ~(NAOMI_UP_KEY | NAOMI_DOWN_KEY);
                        if ((button & (NAOMI_LEFT_KEY | NAOMI_RIGHT_KEY)) == (NAOMI_LEFT_KEY | NAOMI_RIGHT_KEY))
                            button &= ~(NAOMI_LEFT_KEY | NAOMI_RIGHT_KEY);
                    }

                    output[length++] = 1;
                    Span<uint> inputs = stackalloc uint[4];
                    for (int i = 0; i < inputLength;)
                    {
                        switch (input[i])
                        {
                            case 0x20:
                                output[length++] = 1;
                                ReadDigitalIn(buttons, inputs);
                                output[length++] = (inputs[0] & NAOMI_TEST_KEY) != 0 ? (byte)0x80 : (byte)0;
                                Debug.Write("btns ");
                                for (int player = 0; player < input[i + 1]; player++)
                                {
                                    Debug.Write($"P{player + 1 + FirstPlayer} {(inputs[player] >> 8) & 0xff:x2} ");
                                    output[length++] = (byte)(inputs[player] >> 8);
                                    if (input[i + 2] == 2)
                                    {
                                        Debug.Write($"{inputs[player] & 0xff:x2} ");
                                        output[length++] = (byte)inputs[player];
                                    }
                                }
                                i += 3;
                                break;
                            case 0x21:
                                output[length++] = 1;
                                Debug.Write("coins ");
                                for (int slot = 0; slot < input[i + 1]; slot++)
                                {
                                    int player = FirstPlayer + slot;
                                    bool coin = false;
                                    if ((buttons[player] & NAOMI_COIN_KEY) != 0)
                                    {
                                        coin = true;
                                        if (!OldCoinChute[player])
                                            _coinCount[slot]++;
                                    }
                                    OldCoinChute[player] = coin;
                                    Debug.Write($"{slot + 1 + FirstPlayer}:{_coinCount[player]} ");
                                    output[length++] = (byte)((_coinCount[slot] >> 8) & 0x3f);
                                    output[length++] = (byte)_coinCount[slot];
                                }
                                i += 2;
                                break;
                            case 0x22:
                            {
                                output[length++] = 1;
                                int axis = 0;
                                Debug.Write("ana ");
                                if (LightGunAsAnalog)
                                {
                                    for (; axis / 2 < PlayerCount && axis < input[i + 1]; axis += 2)
                                    {
                                        int player = FirstPlayer + axis / 2;
                                        var position = Parent.Machine.Configuration.InputState[Math.Min(player, Parent.Machine.Configuration.InputState.Length - 1)].AbsolutePosition;
                                        ushort x;
                                        ushort y;
                                        if (position.X < 0 || position.X > 639 || position.Y < 0 || position.Y > 479 || (buttons[player] & NAOMI_RELOAD_KEY) != 0)
                                        {
                                            x = 0;
                                            y = 0;
                                        }
                                        else
                                        {
                                            x = (ushort)(position.X * 0xffff / 639);
                                            y = (ushort)(position.Y * 0xffff / 479);
                                        }
                                        Debug.Write($"x,y:{x:x4},{y:x4} ");
                                        output[length++] = (byte)(x >> 8);
                                        output[length++] = (byte)x;
                                        output[length++] = (byte)(y >> 8);
                                        output[length++] = (byte)y;
                                    }
                                }

                                int playerNumber = FirstPlayer;
                                int playerAxis = axis;
                                for (; axis < input[i + 1]; axis++, playerAxis++)
                                {
                                    ushort value;
                                    if (Parent.Machine.Arcade.Devices?.Inputs is { } game)
                                    {
                                        if (playerAxis >= game.Axes.Length || game.Axes[playerAxis].Name is null)
                                        {
                                            playerNumber++;
                                            playerAxis = 0;
                                        }
                                        if (playerNumber < 4)
                                        {
                                            var definition = game.Axes[playerAxis];
                                            if (definition.Type == MapleArcadeAxisType.Half)
                                            {
                                                ushort[] half = Parent.Machine.Configuration.InputState[playerNumber].HalfAxes;
                                                value = definition.Axis switch
                                                {
                                                    4 => half[(int)PlainJoystickTrigger.R],
                                                    5 => half[(int)PlainJoystickTrigger.L],
                                                    6 => half[(int)PlainJoystickTrigger.R2],
                                                    7 => half[(int)PlainJoystickTrigger.L2],
                                                    _ => 0
                                                };
                                                if (definition.Inverted)
                                                    value = (ushort)(0xffff - value);
                                                if (value is >= 0x8000 and < 0x8100)
                                                    value = 0x8100;
                                            }
                                            else
                                            {
                                                value = ReadAnalogAxis(playerNumber, definition.Axis, definition.Inverted);
                                            }
                                        }
                                        else
                                        {
                                            value = 0x8000;
                                        }
                                    }
                                    else
                                    {
                                        value = ReadAnalogAxis(playerNumber, playerAxis, false);
                                    }
                                    Debug.Write($"{axis}:{value:x4} ");
                                    value = Math.Min((ushort)0xff7f, value);
                                    if ((value & 0x80) != 0)
                                        value += 0x100;
                                    output[length++] = (byte)(value >> 8);
                                    output[length++] = (byte)value;
                                }
                                i += 2;
                                break;
                            }
                            case 0x23:
                            {
                                output[length++] = 1;
                                ref var position = ref Parent.Machine.Configuration.InputState[FirstPlayer].RelativePosition;
                                _rotX += (short)(position.X * 3);
                                _rotY -= (short)(position.Y * 3);
                                position.X = 0;
                                position.Y = 0;
                                Debug.Write("rotenc ");
                                for (int channel = 0; channel < input[i + 1]; channel++)
                                {
                                    short value = ReadRotaryEncoders(channel, _rotX, _rotY);
                                    Debug.Write($"{channel}:{(ushort)value:x4} ");
                                    output[length++] = (byte)(value >> 8);
                                    output[length++] = (byte)value;
                                }
                                i += 2;
                                break;
                            }
                            case 0x25:
                            {
                                output[length++] = 1;
                                int player = FirstPlayer + input[i + 1] - 1;
                                ReadLightGun(player, buttons[player], out ushort x, out ushort y);
                                Debug.Write($"lightgun {x:x4},{y:x4} ");
                                output[length++] = (byte)(x >> 8);
                                output[length++] = (byte)x;
                                output[length++] = (byte)(y >> 8);
                                output[length++] = (byte)y;
                                i += 2;
                                break;
                            }
                            case 0x32:
                                Debug.Write($"output({input[i + 1]}) {input[i + 2]:x}");
                                WriteDigitalOut(input[i + 1], input[(i + 2)..]);
                                output[length++] = 1;
                                i += input[i + 1] + 2;
                                break;
                            case 0x33:
                                Debug.Write($"analog output({input[i + 1]}) {input[i + 2]:x}");
                                output[length++] = 1;
                                i += input[i + 1] + 2;
                                break;
                            case 0x30:
                                if (input[i + 1] > 0 && input[i + 1] - 1 < _coinCount.Length)
                                    _coinCount[input[i + 1] - 1] -= (input[i + 2] << 8) + input[i + 3];
                                output[length++] = 1;
                                i += 4;
                                break;
                            case 0x74:
                                int count = input[i + 1];
                                for (int b = 0; b < count; b++)
                                    Parent.Machine.Arcade.Require().Print(input[i + 2 + b]);
                                i += count + 2;
                                output[length++] = 1;
                                output[length++] = 0xf;
                                break;
                            default:
                                Debug.WriteLine($"JVS: Unknown input type {input[i]:x}");
                                output[length++] = 2;
                                i = (int)inputLength;
                                break;
                        }
                    }
                }
                else
                {
                    Debug.WriteLine($"JVS: Unknown JVS command {command:x}");
                    output[length++] = 2;
                }
                break;
        }

        packetLength = (byte)(length - 2);
        byte crc = 0;
        for (int i = 1; i < length; i++)
            crc = (byte)(crc + output[i]);
        output[length++] = crc;
        Debug.WriteLine($"CRC {crc:x}");
        return (uint)length;
    }

}
