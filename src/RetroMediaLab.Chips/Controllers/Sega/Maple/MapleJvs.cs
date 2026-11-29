using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleProtocol;
using System.IO;
using System.Diagnostics;
using System.Numerics;
using System.Text;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleDevices;

namespace RetroMediaLab.Chips.Controllers.Sega.Maple;

internal static partial class MapleDevices
{
    internal static byte[]? Eeprom;
    internal static readonly uint[] NaomiButtons = new uint[32] {
        NAOMI_BTN2_KEY, NAOMI_BTN1_KEY, NAOMI_BTN0_KEY, NAOMI_START_KEY, NAOMI_UP_KEY, NAOMI_DOWN_KEY,
        NAOMI_LEFT_KEY, NAOMI_RIGHT_KEY, NAOMI_BTN5_KEY, NAOMI_BTN4_KEY, NAOMI_BTN3_KEY, NAOMI_COIN_KEY,
        NAOMI_SERVICE_KEY, NAOMI_TEST_KEY, NAOMI_BTN6_KEY, NAOMI_BTN7_KEY, NAOMI_RELOAD_KEY, NAOMI_BTN8_KEY,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0
    };

    internal static string? GetCurrentGameButtonName(DreamcastKey key)
    {
        if (MapleArcadeDevices.Devices?.Inputs is not { } game || key == DreamcastKey.None || key > DreamcastKey.LastBitmapButton)
            return null;
        int position = BitOperations.TrailingZeroCount((uint)key);
        if (position >= NaomiButtons.Length)
            return null;
        uint arcadeKey = MapleSettings.Platform.IsNaomi ? NaomiButtons[position]
            : (MapleSettings.Input.LightGunGame ? MapleConfigMap.AtomiswaveLightGunButtons : MapleConfigMap.AtomiswaveButtons)[position];
        for (int i = 0; game.Buttons[i].Source != 0; i++)
            if (game.Buttons[i].Source == arcadeKey)
                return game.Buttons[i].Name;
        return null;
    }

    internal static string? GetCurrentGameAxisName(DreamcastKey axis)
    {
        if (MapleArcadeDevices.Devices?.Inputs is not { } game || axis == DreamcastKey.None)
            return null;
        for (int i = 0; game.Axes[i].Name is not null; i++)
        {
            switch (game.Axes[i].Axis)
            {
                case 0:
                    if (axis is not (DreamcastKey.AxisLeft or DreamcastKey.AxisRight)) continue;
                    break;
                case 1:
                    if (axis is not (DreamcastKey.AxisUp or DreamcastKey.AxisDown)) continue;
                    break;
                case 2:
                    if (axis is not (DreamcastKey.Axis2Left or DreamcastKey.Axis2Right)) continue;
                    break;
                case 3:
                    if (axis is not (DreamcastKey.Axis2Up or DreamcastKey.Axis2Down)) continue;
                    break;
                case 4: if (axis != DreamcastKey.AxisRt) continue; break;
                case 5: if (axis != DreamcastKey.AxisLt) continue; break;
                case 6: if (axis != DreamcastKey.AxisRt2) continue; break;
                case 7: if (axis != DreamcastKey.AxisLt2) continue; break;
                default: continue;
            }
            return game.Axes[i].Name;
        }
        return null;
    }
}

internal abstract unsafe partial class MapleMie
{
    internal static MapleDevice Create() => new MapleMieImpl();
}

internal abstract unsafe partial class JvsIoBoard
{
    private static readonly bool[] OldCoinChute = new bool[4];
    private byte _nodeId;
    private readonly uint[] _currentMapping = new uint[32];
    private readonly uint[] _p1Mapping = new uint[32];
    private readonly uint[] _p2Mapping = new uint[32];
    private uint _digitalOutput;
    private readonly int[] _coinCount = new int[4];
    protected int PlayerCount;
    protected int DigitalInCount;
    protected int CoinInputCount;
    protected int AnalogCount;
    protected int EncoderCount;
    protected int LightGunCount;
    protected int OutputCount;
    protected bool InitInProgress;
    protected readonly MapleMieImpl Parent;
    protected readonly byte FirstPlayer;
    internal bool LightGunAsAnalog;

    protected JvsIoBoard(byte nodeId, MapleMieImpl parent, int firstPlayer = 0)
    {
        _nodeId = nodeId;
        Parent = parent;
        FirstPlayer = (byte)firstPlayer;
        InitMappings();
    }

    internal uint DigitalOutput => _digitalOutput;
    protected abstract string Id { get; }

    protected virtual void ReadDigitalIn(ReadOnlySpan<uint> buttons, Span<uint> values)
    {
        values[..4].Clear();
        for (int player = FirstPlayer; player < 4; player++)
        {
            for (int i = 0; i < _currentMapping.Length; i++)
                if (_currentMapping[i] == uint.MaxValue)
                {
                    if (_p2Mapping[i] == 0)
                        values[player - FirstPlayer] |= 1u << i;
                    else if (player == 0)
                        values[1] |= _p2Mapping[i];
                }
            uint keycode = buttons[player];
            if (keycode == 0)
                continue;
            if ((keycode & NAOMI_RELOAD_KEY) != 0)
                keycode |= NAOMI_BTN0_KEY;
            if (LightGunAsAnalog && (keycode & NAOMI_BTN0_KEY) != 0)
            {
                var input = MapleConfiguration.InputState[player].AbsolutePosition;
                if (input.X < 0 || input.X > 639 || input.Y < 0 || input.Y > 479 || (keycode & NAOMI_RELOAD_KEY) != 0)
                    keycode |= NAOMI_BTN1_KEY;
            }
            if (player == 1)
                for (int i = 0; i < _p1Mapping.Length; i++)
                    if ((keycode & (1u << i)) != 0)
                        values[0] |= _p1Mapping[i];
            for (int i = 0; i < _currentMapping.Length; i++)
                if ((keycode & (1u << i)) != 0 && _currentMapping[i] != uint.MaxValue)
                    values[player - FirstPlayer] |= _currentMapping[i];
            if (player == 0)
            {
                bool found = false;
                for (int i = 0; i < _p2Mapping.Length; i++)
                {
                    if ((keycode & (1u << i)) != 0)
                        values[1] |= _p2Mapping[i];
                    if (_p2Mapping[i] != 0)
                        found = true;
                }
                if (found)
                    break;
            }
        }
    }

    protected virtual void WriteDigitalOut(int count, ReadOnlySpan<byte> data)
    {
        uint newOutput = _digitalOutput;
        for (int i = 0; i < count && i < 4; i++)
        {
            uint mask = 0xffu << (i * 8);
            newOutput = (newOutput & ~mask) | ((uint)data[i] << (i * 8));
        }
        uint changes = newOutput ^ _digitalOutput;
        for (int i = 0; i < 32; i++)
            if ((changes & (1u << i)) != 0)
                MapleNetworkOutput.Output("lamp" + i, (int)((newOutput >> i) & 1));
        _digitalOutput = newOutput;
    }

    protected virtual void ReadLightGun(int player, uint buttons, out ushort x, out ushort y)
    {
        if ((buttons & NAOMI_RELOAD_KEY) != 0)
        {
            x = 0;
            y = 0;
        }
        else
        {
            var position = MapleConfiguration.InputState[player].AbsolutePosition;
            x = (ushort)position.X;
            y = (ushort)position.Y;
        }
    }

    protected virtual short ReadRotaryEncoders(int channel, short relX, short relY) => channel switch
    {
        0 => relX,
        1 => relY,
        _ => 0
    };

    private void InitMappings()
    {
        Array.Clear(_p1Mapping);
        Array.Clear(_p2Mapping);
        for (int i = 0; i < _currentMapping.Length; i++)
            _currentMapping[i] = 1u << i;
        if (MapleArcadeDevices.Devices?.Inputs is not { } game)
            return;
        for (int i = 0; i < game.Buttons.Length && game.Buttons[i].Source != 0; i++)
        {
            var button = game.Buttons[i];
            int index = 0;
            for (; index < 32; index++)
                if (1u << index == button.Source)
                    break;
            Sh4HostRuntime.Verify(index < 32);
            _p1Mapping[index] = button.P1Target;
            _p2Mapping[index] = button.P2Target;
            if (button.Target != 0)
                _currentMapping[index] = button.Target;
            else if (_p1Mapping[index] != 0 || _p2Mapping[index] != 0)
                _currentMapping[index] = 0;
        }
    }
}

internal class Jvs83713551 : JvsIoBoard
{
    internal Jvs83713551(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : base(nodeId, parent, firstPlayer)
    {
        PlayerCount = 2;
        DigitalInCount = 13;
        CoinInputCount = 2;
        AnalogCount = 8;
        OutputCount = 6;
    }

    protected override string Id => "SEGA ENTERPRISES,LTD.;I/O BD JVS;837-13551 ;Ver1.00;98/10";
}

internal sealed class Jvs83713551NoAnalog : Jvs83713551
{
    internal Jvs83713551NoAnalog(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : base(nodeId, parent, firstPlayer) => AnalogCount = 0;
}

internal sealed class Jvs83713551FourPlayer : Jvs83713551
{
    internal Jvs83713551FourPlayer(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : base(nodeId, parent, firstPlayer)
    {
        PlayerCount = 4;
        DigitalInCount = 12;
        CoinInputCount = 4;
        AnalogCount = 0;
    }
}

internal class Jvs83713938 : JvsIoBoard
{
    internal Jvs83713938(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : base(nodeId, parent, firstPlayer)
    {
        PlayerCount = 1;
        DigitalInCount = 9;
        EncoderCount = 4;
        OutputCount = 8;
    }

    protected override string Id => "SEGA ENTERPRISES,LTD.;837-13938 ENCORDER BD  ;Ver0.01;99/08";
}

internal sealed class Jvs83713938Shootout(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : Jvs83713938(nodeId, parent, firstPlayer)
{
    private bool _button3Down;
    private readonly short[] _lastValue = new short[3];

    protected override void ReadDigitalIn(ReadOnlySpan<uint> buttons, Span<uint> values)
    {
        base.ReadDigitalIn(buttons, values);
        _button3Down = (values[0] & NAOMI_BTN3_KEY) != 0;
    }

    protected override short ReadRotaryEncoders(int channel, short relX, short relY)
    {
        switch (channel)
        {
            case 0: if (!_button3Down) _lastValue[0] = relX; break;
            case 1: if (!_button3Down) _lastValue[1] = relY; break;
            case 2: if (_button3Down) _lastValue[2] = relY; break;
            default: return 0;
        }
        return _lastValue[channel];
    }
}

internal sealed class Jvs83713938Kick4Cash(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : Jvs83713938(nodeId, parent, firstPlayer)
{
    private short _prevRelX;
    private short _prevRelY;
    private float _rotX;
    private float _rotY;

    protected override short ReadRotaryEncoders(int channel, short relX, short relY)
    {
        short deltaX = (short)((relX - _prevRelX) / 2);
        short deltaY = (short)((relY - _prevRelY) / 2);
        short result;
        switch (channel)
        {
            case 0:
                _rotX += (deltaX - deltaY) * 0.7071f;
                result = (short)(int)MathF.Round(_rotX, MidpointRounding.AwayFromZero);
                break;
            case 1:
                _rotY += (deltaX + deltaY) * 0.7071f;
                result = (short)(int)MathF.Round(_rotY, MidpointRounding.AwayFromZero);
                break;
            default:
                result = 0;
                break;
        }
        if (channel == 1)
        {
            _prevRelX += deltaX;
            _prevRelY += deltaY;
        }
        return result;
    }
}

internal sealed class Jvs83713938CrackinDj(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : Jvs83713938(nodeId, parent, firstPlayer)
{
    private readonly short[] _motorRotation = new short[2];
    private readonly short[] _lastRel = new short[2];

    internal override void Serialize(BinaryWriter writer)
    {
        base.Serialize(writer);
        foreach (short rotation in _motorRotation)
            writer.Write(rotation);
    }

    internal override void Deserialize(BinaryReader reader, int version)
    {
        base.Deserialize(reader, version);
        if (version >= 841)
            for (int i = 0; i < _motorRotation.Length; i++)
                _motorRotation[i] = reader.ReadInt16();
    }

    protected override short ReadRotaryEncoders(int channel, short relX, short relY)
    {
        bool turntableOn = (Parent.IoBoards[1].DigitalOutput & 0x10) != 0;
        switch (channel)
        {
            case 0:
                if (turntableOn && relX == _lastRel[0]) _motorRotation[0] -= 10;
                _lastRel[0] = relX;
                return (short)(-relX + _motorRotation[0]);
            case 2:
                if (turntableOn && relY == _lastRel[1]) _motorRotation[1] -= 10;
                _lastRel[1] = relY;
                return (short)(relY + _motorRotation[1]);
            default:
                return 0;
        }
    }
}

internal class Jvs83713844 : JvsIoBoard
{
    internal Jvs83713844(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : base(nodeId, parent, firstPlayer)
    {
        PlayerCount = 2;
        CoinInputCount = 2;
        DigitalInCount = 12;
        AnalogCount = 8;
        OutputCount = 22;
    }

    protected override string Id => "SEGA ENTERPRISES,LTD.;837-13844-01 I/O CNTL BD2 ;Ver1.00;99/07";
}

internal sealed class Jvs83713844Encoders : Jvs83713844
{
    internal Jvs83713844Encoders(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : base(nodeId, parent, firstPlayer)
    {
        DigitalInCount = 8;
        EncoderCount = 4;
    }
}

internal sealed class Jvs83713844Touch : Jvs83713844
{
    internal Jvs83713844Touch(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : base(nodeId, parent, firstPlayer) => LightGunCount = 1;

    protected override void ReadLightGun(int player, uint buttons, out ushort x, out ushort y)
    {
        base.ReadLightGun(player, buttons, out x, out y);
        if ((buttons & NAOMI_BTN0_KEY) != 0)
        {
            x |= 0xf000;
            y |= 0xf000;
        }
    }
}

internal abstract class Jvs83713844MotorBoard(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : Jvs83713844(nodeId, parent, firstPlayer)
{
    protected byte Output;

    internal override void Serialize(BinaryWriter writer)
    {
        writer.Write(Output);
        base.Serialize(writer);
    }

    internal override void Deserialize(BinaryReader reader, int version)
    {
        Output = version >= 826 ? reader.ReadByte() : (byte)0xff;
        base.Deserialize(reader, version);
    }

    protected override void ReadDigitalIn(ReadOnlySpan<uint> buttons, Span<uint> values)
    {
        base.ReadDigitalIn(buttons, values);
        values[0] |= NAOMI_BTN2_KEY | NAOMI_BTN3_KEY | NAOMI_BTN4_KEY | NAOMI_BTN5_KEY;
        if ((Output & 16) != 0) values[0] &= ~NAOMI_BTN5_KEY;
        if ((Output & 32) != 0) values[0] &= ~NAOMI_BTN4_KEY;
        if ((Output & 64) != 0) values[0] &= ~NAOMI_BTN3_KEY;
        if ((Output & 128) != 0) values[0] &= ~NAOMI_BTN2_KEY;
        values[1] |= NAOMI_BTN2_KEY | NAOMI_BTN3_KEY | NAOMI_BTN4_KEY | NAOMI_BTN5_KEY;
        if ((Output & 1) != 0) values[1] &= ~NAOMI_BTN5_KEY;
        if ((Output & 2) != 0) values[1] &= ~NAOMI_BTN4_KEY;
        if ((Output & 4) != 0) values[1] &= ~NAOMI_BTN3_KEY;
        if ((Output & 8) != 0) values[1] &= ~NAOMI_BTN2_KEY;
    }

    protected override void WriteDigitalOut(int count, ReadOnlySpan<byte> data)
    {
        if (count != 3)
            return;
        int input = (data[1] << 6) | (data[2] >> 2);
        input = (input & 0xf0) >> 4 | (input & 0x0f) << 4;
        input = (input & 0xcc) >> 2 | (input & 0x33) << 2;
        input = (input & 0xaa) >> 1 | (input & 0x55) << 1;
        Output = Process((byte)input);
        ReadOnlySpan<byte> lamps = [data[0], (byte)(data[1] & 0xfc)];
        base.WriteDigitalOut(2, lamps);
    }

    protected abstract byte Process(byte input);
}

internal sealed class Jvs83713844WaveRunner(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : Jvs83713844MotorBoard(nodeId, parent, firstPlayer)
{
    protected override byte Process(byte input)
    {
        int output = (byte)~Output;
        if (input == 0xff)
            output = 0;
        else if ((input & 0xf) == 0xf)
        {
            input >>= 4;
            output = 1 << (input > 7 ? 14 - input : input);
        }
        else if ((input & 0xf0) == 0xf0)
        {
            input &= 0xf;
            output = 1 << (input > 7 ? input - 7 : 7 - input);
        }
        return (byte)~output;
    }
}

internal class Jvs83713844Racing(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : Jvs83713844MotorBoard(nodeId, parent, firstPlayer)
{
    private bool _testMode;
    private byte _damperHigh = 8;
    private bool _active;
    private float _motorPower = 1f;
    private float _springSat;
    private float _springSpeed;
    private float _torque;
    private float _damper;
    private bool _tokyoBus;

    internal override void Serialize(BinaryWriter writer)
    {
        writer.Write(_testMode);
        writer.Write(_damperHigh);
        writer.Write(_active);
        writer.Write(_motorPower);
        writer.Write(_springSat);
        writer.Write(_springSpeed);
        writer.Write(_torque);
        writer.Write(_damper);
        base.Serialize(writer);
    }

    internal override void Deserialize(BinaryReader reader, int version)
    {
        _testMode = version >= 826 && reader.ReadBoolean();
        if (version >= 846)
        {
            _damperHigh = reader.ReadByte();
            _active = reader.ReadBoolean();
            _motorPower = reader.ReadSingle();
            _springSat = reader.ReadSingle();
            _springSpeed = reader.ReadSingle();
            _torque = reader.ReadSingle();
            _damper = reader.ReadSingle();
        }
        else
        {
            _damperHigh = 8;
            _active = false;
            _motorPower = 1f;
            _springSat = 0f;
            _springSpeed = 0f;
            _torque = 0f;
            _damper = 0f;
        }
        base.Deserialize(reader, version);
        if (_active)
        {
            MapleHaptics.SetSpring(0, _springSat, _springSpeed);
            MapleHaptics.SetTorque(0, _torque);
            MapleHaptics.SetDamper(0, _damper, _damper / 2f);
        }
        else
        {
            MapleHaptics.StopAll(0);
        }
    }

    internal void SetTokyoBusMode(bool enable) => _tokyoBus = enable;

    protected override byte Process(byte input)
    {
        input = (byte)~input;
        MapleNetworkOutput.Output("m3ffb", input);
        int output = 0;
        switch (input)
        {
            case 0:
            case 1:
            case 2:
                if (!_active) _motorPower = 0.6f + input * 0.2f;
                break;
            case 0xf0:
                _active = false;
                _testMode = true;
                break;
            case 0xfe:
                _active = true;
                break;
            case 0xff:
                _testMode = false;
                _active = false;
                MapleHaptics.StopAll(0);
                break;
            case 0xf1: output = 0x10; break;
            case 0xfa: _motorPower = 1f; break;
            case 0xfb: _motorPower = 0.9f; break;
            case 0xfc: _motorPower = 0.8f; break;
            case 0xfd: _motorPower = 0.6f; break;
            default:
                if (_active)
                {
                    if (input is >= 0x40 and <= 0x7f)
                    {
                        if (_tokyoBus)
                        {
                            if (input <= 0x4a)
                                _motorPower = (input & 0xf) / 10f;
                        }
                        else
                        {
                            _springSat = (input & 0xf) / 15f * _motorPower;
                            int speed = (input >> 4) & 3;
                            _springSpeed = speed == 3 ? 1f : speed == 2 ? 0.67f : speed == 1 ? 0.33f : 0.67f;
                            MapleHaptics.SetSpring(0, _springSat, _springSpeed);
                        }
                    }
                    else if (input is >= 0x80 and <= 0xbf)
                    {
                        float value = (input & 0x3f) / 63f * _motorPower / 2f;
                        MapleHaptics.SetSine(0, value, 25f, 650);
                    }
                    else if (input is >= 0xe0 and <= 0xef)
                    {
                        _torque = (input < 0xe8 ? 0xe0 - input : input - 0xe8) / 7f;
                        MapleHaptics.SetTorque(0, _torque);
                    }
                    else if ((input & 0xf0) == 0xc0)
                    {
                        byte value = (byte)((_damperHigh << 4) | (input & 0xf));
                        _damper = Math.Abs(value - 0x80) / 128f * _motorPower;
                        MapleHaptics.SetDamper(0, _damper, _damper / 2f);
                    }
                    else if ((input & 0xf0) == 0xd0)
                    {
                        _damperHigh = (byte)(input & 0xf);
                    }
                }
                break;
        }
        if (_testMode)
            output = input;
        output = (output & 0xf0) >> 4 | (output & 0x0f) << 4;
        output = (output & 0xcc) >> 2 | (output & 0x33) << 2;
        output = (output & 0xaa) >> 1 | (output & 0x55) << 1;
        return (byte)output;
    }
}

internal sealed class Jvs83713844EighteenWheeler(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : Jvs83713844Racing(nodeId, parent, firstPlayer)
{
    private sbyte _gear;
    private bool _transitionWait;

    internal override void Serialize(BinaryWriter writer)
    {
        writer.Write(_gear);
        base.Serialize(writer);
    }

    internal override void Deserialize(BinaryReader reader, int version)
    {
        if (version >= 826)
            _gear = reader.ReadSByte();
        base.Deserialize(reader, version);
    }

    protected override void ReadDigitalIn(ReadOnlySpan<uint> buttons, Span<uint> values)
    {
        base.ReadDigitalIn(buttons, values);
        if ((buttons[0] & NAOMI_BTN2_KEY) != 0)
        {
            _gear = -1;
        }
        else if ((buttons[0] & NAOMI_BTN1_KEY) != 0)
        {
            if (!_transitionWait)
            {
                _gear = _gear == 0 ? (sbyte)1 : (sbyte)0;
                _transitionWait = true;
            }
        }
        else
        {
            _transitionWait = false;
        }
        switch (_gear)
        {
            case -1:
                values[1] |= NAOMI_LEFT_KEY | NAOMI_DOWN_KEY;
                values[1] &= ~NAOMI_UP_KEY;
                break;
            default:
                values[1] |= NAOMI_DOWN_KEY;
                values[1] &= ~(NAOMI_UP_KEY | NAOMI_LEFT_KEY);
                break;
            case 1:
                values[1] &= ~(NAOMI_LEFT_KEY | NAOMI_DOWN_KEY);
                values[1] |= NAOMI_UP_KEY;
                break;
        }
    }

    protected override ushort ReadAnalogAxis(int player, int axis, bool inverted)
    {
        ushort result = base.ReadAnalogAxis(player, axis, inverted);
        return axis == 0 ? Math.Min((ushort)0xefff, Math.Max((ushort)0x1000, result)) : result;
    }
}

internal sealed class Jvs83713844Samba(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : Jvs83713844(nodeId, parent, firstPlayer)
{
    protected override ushort ReadAnalogAxis(int player, int axis, bool inverted)
    {
        int result = Math.Min(base.ReadAnalogAxis(player, axis, inverted) & ~0xff, 0xf000);
        if (axis == 0)
            result = Math.Max(result - 0x2000, 0);
        else if (axis == 2)
            result = Math.Min(result + 0x2000, 0xf000);
        return (ushort)result;
    }
}

internal sealed class JvsNamcoJyu : JvsIoBoard
{
    internal JvsNamcoJyu(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : base(nodeId, parent, firstPlayer)
    {
        PlayerCount = 2;
        CoinInputCount = 2;
        DigitalInCount = 12;
        OutputCount = 16;
        LightGunCount = 2;
    }

    protected override string Id => "namco ltd.;JYU-PCB;Ver1.00;JPN,2Coins 2Guns";
}

internal sealed class JvsNamcoFcb : JvsIoBoard
{
    internal JvsNamcoFcb(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : base(nodeId, parent, firstPlayer)
    {
        PlayerCount = 1;
        CoinInputCount = 2;
        DigitalInCount = 16;
        OutputCount = 6;
        LightGunCount = 1;
        AnalogCount = 7;
        EncoderCount = 2;
    }

    protected override string Id => "namco ltd.;FCB;Ver1.0;JPN,Touch Panel & Multipurpose";

    protected override ushort ReadAnalogAxis(int player, int axis, bool inverted)
    {
        if (InitInProgress)
            return 0;
        var position = MapleConfiguration.InputState[Math.Min(player, MapleConfiguration.InputState.Length - 1)].AbsolutePosition;
        return position.X < 0 || position.X > 639 || position.Y < 0 || position.Y > 479 ? (ushort)0 : (ushort)0x8000;
    }
}

internal sealed class JvsNamcoFca : JvsIoBoard
{
    internal JvsNamcoFca(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : base(nodeId, parent, firstPlayer)
    {
        PlayerCount = 1;
        CoinInputCount = 1;
        DigitalInCount = 16;
        OutputCount = 6;
        AnalogCount = 7;
        EncoderCount = 2;
    }

    protected override string Id => "namco ltd.;FCA-1;Ver1.01;JPN,Multipurpose + Rotary Encoder";
}

internal sealed class JvsNamcoV226 : JvsIoBoard
{
    private sbyte _axisY;

    internal JvsNamcoV226(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : base(nodeId, parent, firstPlayer)
    {
        PlayerCount = 1;
        DigitalInCount = 16;
        CoinInputCount = 1;
        AnalogCount = 12;
        OutputCount = 6;
    }

    protected override string Id => "SEGA ENTERPRISES,LTD.;I/O BD JVS;837-13551 ;Ver1.00;98/10";

    protected override void ReadDigitalIn(ReadOnlySpan<uint> buttons, Span<uint> values)
    {
        base.ReadDigitalIn(buttons, values);
        values[0] = ((values[0] & NAOMI_BTN0_KEY) << 6)
            | ((values[1] & NAOMI_BTN0_KEY) << 2)
            | ((values[2] & NAOMI_BTN0_KEY) << 1)
            | ((values[3] & NAOMI_BTN0_KEY) >> 1)
            | ((values[0] & NAOMI_BTN3_KEY) << 3)
            | (values[0] & (NAOMI_TEST_KEY | NAOMI_SERVICE_KEY | NAOMI_UP_KEY | NAOMI_DOWN_KEY));
    }

    private ushort ReadJoystickX(int joystick)
    {
        var state = MapleConfiguration.InputState[joystick];
        sbyte axisX = (sbyte)(state.FullAxes[(int)PlainJoystickAxis.X1] >> 8);
        _axisY = (sbyte)(state.FullAxes[(int)PlainJoystickAxis.Y1] >> 8);
        LimitJoystickMagnitude(64, ref axisX, ref _axisY);
        return (ushort)(Math.Min(0xff, 0x80 - axisX) << 8);
    }

    private ushort ReadJoystickY(int joystick) => (ushort)(Math.Min(0xff, 0x80 - _axisY) << 8);

    protected override ushort ReadAnalogAxis(int player, int axis, bool inverted) => axis switch
    {
        0 => ReadJoystickX(0), 1 => ReadJoystickY(0),
        2 => ReadJoystickX(1), 3 => ReadJoystickY(1),
        4 => ReadJoystickX(2), 5 => ReadJoystickY(2),
        6 => ReadJoystickX(3), 7 => ReadJoystickY(3),
        8 => MapleConfiguration.InputState[0].HalfAxes[(int)PlainJoystickTrigger.R],
        9 => MapleConfiguration.InputState[1].HalfAxes[(int)PlainJoystickTrigger.R],
        10 => MapleConfiguration.InputState[2].HalfAxes[(int)PlainJoystickTrigger.R],
        11 => MapleConfiguration.InputState[3].HalfAxes[(int)PlainJoystickTrigger.R],
        _ => 0x8000
    };
}

internal sealed class JvsNamcoV226Pcb : JvsIoBoard
{
    private sbyte _axisY;

    internal JvsNamcoV226Pcb(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : base(nodeId, parent, firstPlayer)
    {
        PlayerCount = 2;
        DigitalInCount = 16;
        CoinInputCount = 1;
        AnalogCount = 12;
        OutputCount = 6;
    }

    protected override string Id => "SEGA ENTERPRISES,LTD.;I/O BD JVS;837-13551 ;Ver1.00;98/10";

    protected override void ReadDigitalIn(ReadOnlySpan<uint> buttons, Span<uint> values)
    {
        base.ReadDigitalIn(buttons, values);
        for (int player = FirstPlayer; player < FirstPlayer + PlayerCount && player < 4; player++)
        {
            uint trigger = (uint)(MapleConfiguration.InputState[player].HalfAxes[(int)PlainJoystickTrigger.R] >> 10);
            int index = player - FirstPlayer;
            values[index] = ((trigger & 0x20) << 3) | ((trigger & 0x10) << 5) | ((trigger & 8) << 7)
                | ((trigger & 4) << 9) | ((trigger & 2) << 11) | ((trigger & 1) << 13)
                | (values[index] & (NAOMI_SERVICE_KEY | NAOMI_TEST_KEY | NAOMI_START_KEY))
                | ((values[index] & NAOMI_BTN0_KEY) >> 4);
        }
    }

    private ushort ReadJoystickX(int joystick)
    {
        var state = MapleConfiguration.InputState[joystick];
        sbyte axisX = (sbyte)(state.FullAxes[(int)PlainJoystickAxis.X1] >> 8);
        _axisY = (sbyte)(state.FullAxes[(int)PlainJoystickAxis.Y1] >> 8);
        LimitJoystickMagnitude(48, ref axisX, ref _axisY);
        return (ushort)((axisX + 128) << 8);
    }

    private ushort ReadJoystickY(int joystick) => (ushort)(Math.Min(0xff, 0x80 - _axisY) << 8);

    protected override ushort ReadAnalogAxis(int player, int axis, bool inverted) => axis switch
    {
        0 => ReadJoystickX(player), 1 => ReadJoystickY(player),
        4 => ReadJoystickX(player + 1), 5 => ReadJoystickY(player + 1),
        8 when player == 0 => ReadJoystickX(player + 2), 9 when player == 0 => ReadJoystickY(player + 2),
        _ => 0x8000
    };
}

internal sealed class Jvs83713551Mushiking(byte nodeId, MapleMieImpl parent, int firstPlayer = 0) : Jvs83713551(nodeId, parent, firstPlayer)
{
    private bool _testDown;

    protected override void ReadDigitalIn(ReadOnlySpan<uint> buttons, Span<uint> values)
    {
        base.ReadDigitalIn(buttons, values);
        if ((values[0] & NAOMI_TEST_KEY) == 0)
        {
            values[0] |= NAOMI_START_KEY;
            _testDown = false;
        }
        else if (!_testDown)
        {
            _testDown = true;
            values[0] &= ~NAOMI_TEST_KEY;
        }
        values[0] &= ~NAOMI_RIGHT_KEY;
        values[1] &= ~NAOMI_START_KEY;
    }
}

internal abstract unsafe partial class MapleBaseMie
{
    private static byte[]? _firmwareRam;
    private static readonly byte[] JvsId = new byte[56];

    static MapleBaseMie() => Encoding.ASCII.GetBytes("315-6149    COPYRIGHT SEGA ENTERPRISES CO,LTD.  1998", JvsId);

    protected partial void Reply(byte code, byte sizeWords)
    {
        W8(code);
        W8(0);
        W8(0x20);
        W8(sizeWords);
    }

    internal override partial uint RawDma(uint* input, uint inputLength, uint* output)
    {
#if DUMP_JVS
        Console.Write("JVS IN: ");
        foreach (byte value in new ReadOnlySpan<byte>(input, (int)inputLength))
            Console.Write($"{value:x2} ");
        Console.WriteLine();
#endif
        uint outputLength = 0;
        DmaBufferOut = (byte*)output;
        DmaCountOut = &outputLength;
        DmaBufferIn = (byte*)input + 4;
        DmaCountIn = inputLength - 4;

        uint command = *(byte*)input;
        DmaBufferOut += 4;
        uint response = Dma(command);
        if (response != MDRE_UnknownCmd)
        {
            uint recipient = (input[0] >> 8) & 0xff;
            uint sender = (input[0] >> 16) & 0xff;
            output[0] = response | (sender << 8) | (recipient << 16) | ((outputLength / 4) << 24);
            return outputLength + 4;
        }
        DmaBufferOut -= 4;

        switch (command)
        {
            case MDC_JVSCommand:
                Handle86Subcommand();
                break;
            case MDC_JVSUploadFirmware:
                _firmwareRam ??= new byte[0x10000];
                if (DmaBufferIn[1] == 0xff)
                {
                    uint hash = System.IO.Hashing.XxHash32.HashToUInt32(_firmwareRam);
                    Debug.WriteLine($"JVS Firmware hash {hash:x8}");
                    FirmwareLoaded(hash);
#if DUMP_JVS_FW
                    for (int i = 0; ; i++)
                    {
                        string filename = $"z80_fw_{i}.bin";
                        if (!File.Exists(filename))
                        {
                            Debug.WriteLine($"Saving JVS firmware to {filename}");
                            using var stream = File.Create(filename);
                            foreach (byte value in _firmwareRam)
                            {
                                if (OperatingSystem.IsWindows() && value == (byte)'\n')
                                    stream.WriteByte((byte)'\r');
                                stream.WriteByte(value);
                            }
                            break;
                        }
                    }
#endif
                    _firmwareRam = null;
                    Reply((byte)MDRS_DeviceReply);
                    break;
                }
                int bytes = DmaBufferIn[0] == 0xff ? 0x1c : 0x18;
                ushort address = (ushort)((DmaBufferIn[2] << 8) + DmaBufferIn[3]);
                new ReadOnlySpan<byte>(DmaBufferIn + 4, bytes).CopyTo(_firmwareRam.AsSpan(address));
                byte sum = 0;
                for (int i = 0; i < 0x1c; i++)
                    sum += DmaBufferIn[i];
                Reply((byte)MDC_JVSUploadFirmware, 1);
                W32(sum);
                Reply((byte)MDRS_DeviceReply);
                break;
            case MDC_JVSGetId:
                Debug.WriteLine($"bus[{BusId}] JVS Get Id");
                Reply((byte)MDRS_JVSGetIdReply, 7);
                WBytes(JvsId.AsSpan(0, 28));
                Reply((byte)MDRS_JVSGetIdReply, 5);
                WBytes(JvsId.AsSpan(28, 20));
                break;
            default:
                Debug.WriteLine($"BaseMIE: Unknown Maple command {command:x}");
                Reply((byte)MDRE_UnknownCmd);
                break;
        }
#if DUMP_JVS
        Console.Write("JVS OUT: ");
        foreach (byte value in new ReadOnlySpan<byte>(output, (int)outputLength))
            Console.Write($"{value:x2} ");
        Console.WriteLine();
#endif
        return outputLength;
    }

    protected override partial uint Dma(uint command)
    {
        switch (command)
        {
            case MDC_JVSSelfTest:
                W32(0);
                return MDRS_JVSSelfTestReply;
            case MDC_DeviceRequest:
                return MDRS_DeviceStatus;
            case MDC_AllStatusReq:
                return MDRS_DeviceStatusAll;
            case MDC_DeviceReset:
            case MDC_DeviceKill:
                return MDRS_DeviceReply;
            default:
                return MDRE_UnknownCmd;
        }
    }

    protected virtual partial void Handle86Subcommand()
    {
        Debug.WriteLine($"BaseMIE: Unhandled JVS command (0x86) subcode {DmaBufferIn[0]:x}");
        Reply((byte)MDRE_UnknownCmd);
    }
}

internal sealed unsafe class MapleMieImpl : MapleMie
{
    private const byte AllNodes = 0xff;
    internal readonly List<JvsIoBoard> IoBoards = [];
    private bool _crazyMode;
    private bool _hotd2p;
    private bool _derby;
    private readonly byte[,] _repeatRequests = new byte[32, 256];
    private readonly byte[,] _receiveBuffer = new byte[32, 258];
    private readonly uint[] _receiveLength = new uint[32];
    private readonly byte[] _eeprom = new byte[128];
    private Sh4SerialPipe? _serialPipe;

    internal override MapleDeviceType DeviceType => MapleDeviceType.NaomiJamma;
    internal override void SetPipe(Sh4SerialPipe? pipe) => _serialPipe = pipe;
    internal override void UpdateStatus() { }

    private byte SenseLine(uint node) => node == IoBoards.Count ? (byte)0x8e : (byte)0x8f;

    private string GetEepromPath() => MapleSettings.Naomi.Slave ? "" :
        MapleHostStorage.GetArcadeFlashPath() + (_derby ? "-main.eeprom" : ".eeprom");

    internal MapleMieImpl()
    {
        if (MapleSettings.Naomi.DrivingSimSlave == 0 && !MapleSettings.Naomi.Slave)
        {
            string gameId = MapleSettings.Content.GameId;
            if (gameId == "POWER STONE 2 JAPAN")
            {
                Debug.WriteLine($"Enabling 4-player setup for game {gameId}");
                IoBoards.Add(new Jvs83713551FourPlayer(1, this));
                MapleSettings.Input.FourPlayerGames = true;
            }
            else if (gameId is "DYNAMIC GOLF" or "KICK '4' CASH"
                || gameId.StartsWith("SHOOTOUT POOL", StringComparison.Ordinal)
                || gameId.StartsWith("CRACKIN'DJ", StringComparison.Ordinal))
            {
                Debug.WriteLine($"Enabling JVS rotary encoders for game {gameId}");
                if (gameId.StartsWith("SHOOTOUT POOL", StringComparison.Ordinal))
                    IoBoards.Add(new Jvs83713938Shootout(1, this));
                else if (gameId == "KICK '4' CASH")
                    IoBoards.Add(new Jvs83713938Kick4Cash(1, this));
                else if (gameId.StartsWith("CRACKIN'DJ", StringComparison.Ordinal))
                    IoBoards.Add(new Jvs83713938CrackinDj(1, this));
                else
                    IoBoards.Add(new Jvs83713938(1, this));
                IoBoards.Add(new Jvs83713551(2, this));
                MapleSettings.Input.MouseGame = true;
            }
            else if (gameId == "OUTTRIGGER     JAPAN")
            {
                Debug.WriteLine($"Enabling JVS rotary encoders for game {gameId}");
                IoBoards.Add(new Jvs83713938(1, this));
                IoBoards.Add(new Jvs83713551NoAnalog(2, this));
            }
            else if (gameId == "SEGA MARINE FISHING JAPAN")
            {
                Debug.WriteLine($"Enabling specific JVS setup for game {gameId}");
                IoBoards.Add(new Jvs83713844(1, this));
            }
            else if (gameId == "RINGOUT 4X4 JAPAN")
            {
                Debug.WriteLine($"Enabling specific JVS setup for game {gameId}");
                IoBoards.Add(new Jvs83713551(1, this));
                IoBoards.Add(new Jvs83713551(2, this, 2));
                MapleSettings.Input.FourPlayerGames = true;
            }
            else if (gameId is "VIRTUA ATHLETE" or "ROYAL RUMBLE" or "BEACH SPIKERS JAPAN" or "MJ JAPAN")
            {
                Debug.WriteLine($"Enabling specific JVS setup for game {gameId}");
                IoBoards.Add(new Jvs83713551(1, this, 2));
                IoBoards.Add(new Jvs83713551(2, this, 0));
                MapleSettings.Input.FourPlayerGames = true;
            }
            else if (gameId == "NINJA ASSAULT")
            {
                Debug.WriteLine($"Enabling lightgun setup for game {gameId}");
                IoBoards.Add(new JvsNamcoJyu(1, this));
                MapleSettings.Input.LightGunGame = true;
            }
            else if (gameId is "THE MAZE OF THE KINGS" or " CONFIDENTIAL MISSION ---------"
                or "DEATH CRIMSON OX" or "LUPIN THE THIRD  -THE SHOOTING-"
                || gameId.StartsWith("hotd2", StringComparison.Ordinal))
            {
                Debug.WriteLine($"Enabling lightgun as analog setup for game {gameId}");
                IoBoards.Add(new Jvs83713551(1, this) { LightGunAsAnalog = true });
                MapleSettings.Input.LightGunGame = true;
            }
            else if (gameId == "MAZAN")
            {
                Debug.WriteLine($"Enabling specific JVS setup for game {gameId}");
                IoBoards.Add(new JvsNamcoFcb(1, this));
                IoBoards.Add(new JvsNamcoFcb(2, this));
                MapleSettings.Input.LightGunGame = true;
            }
            else if (gameId == " BIOHAZARD  GUN SURVIVOR2")
            {
                Debug.WriteLine($"Enabling specific JVS setup for game {gameId}");
                IoBoards.Add(new JvsNamcoFca(1, this));
            }
            else if (gameId == "INU NO OSANPO")
            {
                Debug.WriteLine($"Enabling specific JVS setup for game {gameId}");
                IoBoards.Add(new Jvs83713844Encoders(1, this));
            }
            else if (gameId is " TOUCH DE UNOH -------------" or " TOUCH DE UNOH 2 -----------" or "MIRAI YOSOU STUDIO")
            {
                Debug.WriteLine($"Enabling specific JVS setup for game {gameId}");
                IoBoards.Add(new Jvs83713844Touch(1, this));
                MapleSettings.Input.LightGunGame = true;
            }
            else if (gameId == "WORLD KICKS")
            {
                Debug.WriteLine($"Enabling specific JVS setup for game {gameId}");
                IoBoards.Add(new JvsNamcoV226(1, this));
                MapleSettings.Input.FourPlayerGames = true;
            }
            else if (gameId == "WORLD KICKS PCB")
            {
                Debug.WriteLine($"Enabling specific JVS setup for game {gameId}");
                IoBoards.Add(new JvsNamcoV226Pcb(1, this, 2));
                IoBoards.Add(new JvsNamcoV226Pcb(2, this));
                MapleSettings.Input.FourPlayerGames = true;
            }
            else if (gameId == "WAVE RUNNER GP")
            {
                Debug.WriteLine($"Enabling specific JVS setup for game {gameId}");
                IoBoards.Add(new Jvs83713844WaveRunner(1, this));
            }
            else if (gameId == "  18WHEELER")
            {
                Debug.WriteLine($"Enabling specific JVS setup for game {gameId}");
                IoBoards.Add(new Jvs83713844EighteenWheeler(1, this));
            }
            else if (gameId is "F355 CHALLENGE JAPAN" or "TOKYO BUS GUIDE")
            {
                Debug.WriteLine($"Enabling specific JVS setup for game {gameId}");
                var board = new Jvs83713844Racing(1, this);
                IoBoards.Add(board);
                if (gameId == "TOKYO BUS GUIDE")
                    board.SetTokyoBusMode(true);
            }
            else if (gameId.StartsWith("MKG TKOB", StringComparison.Ordinal)
                || gameId.StartsWith("MUSHIKING", StringComparison.Ordinal)
                || gameId == "MUSHIUSA '04 1ST VER0.900-")
            {
                IoBoards.Add(new Jvs83713551Mushiking(1, this));
            }
            else if (gameId == "ANPANMAN POPCORN KOUJOU 2")
            {
                IoBoards.Add(new Jvs83713844(1, this));
            }
            else if (gameId == "SAMBA DE AMIGO")
            {
                IoBoards.Add(new Jvs83713844Samba(1, this));
            }
            else
            {
                if (gameId is "POKASUKA GHOST (JAPANESE)" or "TOUCH DE ZUNO (JAPAN)")
                    MapleSettings.Input.LightGunGame = true;
                IoBoards.Add(new Jvs83713551(1, this));
            }
            _derby = gameId.StartsWith(" DERBY", StringComparison.Ordinal) && MapleSettings.MultiboardSlaves >= 2;
        }

        string path = GetEepromPath();
        FileStream? stream = null;
        if (path.Length != 0)
        {
            try { stream = File.OpenRead(path); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        if (stream is not null)
        {
            using (stream)
            {
                int count = 0;
                try
                {
                    count = stream.ReadAtLeast(_eeprom, _eeprom.Length, false);
                }
                catch (IOException)
                {
                }
                if (count != _eeprom.Length)
                    Trace.TraceWarning($"Failed or truncated read of EEPROM '{path}'");
            }
            Debug.WriteLine($"Loaded EEPROM from {path}");
        }
        else if (MapleArcadeDevices.Devices?.DefaultEeprom is { } defaults)
        {
            Debug.WriteLine("Using default EEPROM file");
            defaults.AsSpan(0, _eeprom.Length).CopyTo(_eeprom);
        }
        else
        {
            Debug.WriteLine($"EEPROM file not found at {path} and no default found");
            Array.Clear(_eeprom);
        }
        if (MapleSettings.GgpoEnabled)
            System.Security.Cryptography.MD5.HashData(_eeprom, MapleSettings.EepromDigest);
        Eeprom = _eeprom;
    }

    public override void Dispose()
    {
        Eeprom = null;
        base.Dispose();
    }

    private void SendJvsMessage(uint node, uint channel, uint length, ReadOnlySpan<byte> data)
    {
        if (node - 1 < IoBoards.Count)
        {
            Span<byte> response = stackalloc byte[256];
            uint outputLength = IoBoards[(int)node - 1].HandleJvsMessage(data, length, response);
            if (outputLength > 0 && _receiveLength[channel] + outputLength + 3 <= 258)
            {
                int offset = (int)_receiveLength[channel];
                int channelIndex = (int)channel;
                Span<byte> output = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref _receiveBuffer[channelIndex, offset], 258 - offset);
                if (_crazyMode)
                {
                    output[0] = 0;
                    output[1] = (byte)outputLength;
                    response[..(int)outputLength].CopyTo(output[2..]);
                    _receiveLength[channel] += outputLength + 2;
                }
                else
                {
                    output[0] = (byte)node;
                    output[1] = 0;
                    output[2] = (byte)outputLength;
                    response[..(int)outputLength].CopyTo(output[3..]);
                    _receiveLength[channel] += outputLength + 3;
                }
            }
        }
    }

    private void SendJvsMessages(uint node, uint channel, bool useRepeat, uint length, byte* source, bool repeatFirst)
    {
        Span<byte> buffer = stackalloc byte[256];
        if (source != null)
            new ReadOnlySpan<byte>(source, (int)length).CopyTo(buffer);
        if (node == AllNodes)
        {
            for (uint i = 0; i < IoBoards.Count; i++)
                SendJvsMessage(i + 1, channel, length, buffer);
        }
        else if (node is >= 1 and <= 32)
        {
            int index = (int)node - 1;
            int repeatLength = _repeatRequests[index, 0];
            if (useRepeat && repeatLength > 0)
            {
                var repeated = System.Runtime.InteropServices.MemoryMarshal.CreateReadOnlySpan(ref _repeatRequests[index, 1], repeatLength);
                if (repeatFirst)
                {
                    buffer[..(int)length].CopyTo(buffer[repeatLength..]);
                    repeated.CopyTo(buffer);
                }
                else
                {
                    repeated.CopyTo(buffer[(int)length..]);
                }
                length += (uint)repeatLength;
            }
            SendJvsMessage(node, channel, length, buffer);
        }
    }

    private bool ReceiveJvsMessages(uint channel)
    {
        const uint headerLength = 5 * sizeof(uint) + 3;
        uint words = (_receiveLength[channel] + headerLength - 1) / 4 + 1;
        if (_receiveLength[channel] == 0)
        {
            Reply((byte)MDRS_JVSReply, 5);
            W8(0x32);
        }
        else
        {
            Reply((byte)MDRS_JVSReply, (byte)words);
            W8(0x16);
        }
        W8(0xff);
        W8(0xff);
        W8(0xff);
        W32(0xffffff00);
        W32(0);
        W32(0);

        if (_receiveLength[channel] == 0)
        {
            W32(0);
            return false;
        }

        W8(0);
        W8(channel);
        W8(_crazyMode ? (byte)0x8e : SenseLine(_receiveBuffer[channel, 0]));
        uint length = words * 4 - headerLength;
        var output = new Span<byte>(DmaBufferOut, (int)length);
        int payload = (int)_receiveLength[channel];
        System.Runtime.InteropServices.MemoryMarshal.CreateReadOnlySpan(ref _receiveBuffer[channel, 0], payload).CopyTo(output);
        output[payload..].Clear();
        DmaBufferOut += length;
        *DmaCountOut += length;
        _receiveLength[channel] = 0;
        return true;
    }

    protected override void Handle86Subcommand()
    {
        if (DmaCountIn == 0)
        {
            Reply((byte)MDRS_JVSReply);
            return;
        }
        uint subcode = DmaBufferIn[0];
        if (_crazyMode)
        {
            switch (subcode)
            {
                case 0x13: subcode = 0x17; break;
                case 0x17: subcode = 0x13; break;
            }
        }
        byte node = 0;
        byte* command = null;
        uint length = 0;
        byte channel = 0;
        if (DmaCountIn >= 3)
        {
            if (subcode != 0x13 && DmaCountIn >= 8)
            {
                node = DmaBufferIn[6];
                length = DmaBufferIn[7];
                command = DmaBufferIn + 8;
                channel = (byte)(DmaBufferIn[5] & 0x1f);
            }
            else
            {
                node = DmaBufferIn[1];
                length = DmaBufferIn[2];
                command = DmaBufferIn + 3;
            }
        }

        switch (subcode)
        {
            case 0x13:
                if (length > 0 && node is > 0 and <= 0x1f)
                {
                    Debug.WriteLine($"JVS node {node}: Storing {length} cmd bytes");
                    _repeatRequests[node - 1, 0] = (byte)length;
                    new ReadOnlySpan<byte>(command, (int)length).CopyTo(
                        System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref _repeatRequests[node - 1, 1], (int)length));
                }
                Reply((byte)MDRS_JVSReply, 1);
                W8((uint)DmaBufferIn[0] + 1);
                W8(0);
                W8(length + 1);
                W8(0);
                break;
            case 0x15:
                ReceiveJvsMessages(DmaBufferIn[1]);
                if (_hotd2p)
                {
                    SendJvsMessages(node, channel, true, length, command, false);
                    Reply((byte)MDRS_JVSReply, 1);
                    W8(0x18);
                    W8(channel);
                    W8(SenseLine(node));
                    W8(0);
                }
                break;
            case 0x17:
                _receiveLength[channel] = 0;
                SendJvsMessages(node, channel, false, length, command, false);
                Reply((byte)MDRS_JVSReply, 1);
                W8(0x18);
                W8(channel);
                W8(0x8e);
                W8(0);
                break;
            case 0x19:
                _receiveLength[channel] = 0;
                SendJvsMessages(node, channel, true, length, command, true);
                Reply((byte)MDRS_JVSReply, 1);
                W8(0x18);
                W8(channel);
                W8(SenseLine(node));
                W8(0);
                break;
            case 0x21:
                _receiveLength[channel] = 0;
                SendJvsMessages(node, channel, true, length, command, false);
                Reply((byte)MDRS_JVSReply, 1);
                W8(0x18);
                W8(channel);
                W8(SenseLine(node));
                W8(0);
                break;
            case 0x35:
                ReceiveJvsMessages(channel);
                goto case 0x27;
            case 0x27:
                _receiveLength[channel] = 0;
                uint count = DmaBufferIn[6];
                uint index = 7;
                for (uint i = 0; i < count; i++)
                {
                    node = DmaBufferIn[index];
                    length = DmaBufferIn[index + 1];
                    command = DmaBufferIn + index + 2;
                    index += length + 2;
                    SendJvsMessages(node, channel, true, length, command, false);
                }
                Reply((byte)MDRS_JVSReply, 1);
                W8(0x26);
                W8(channel);
                W8(SenseLine(node));
                W8(0);
                break;
            case 0x33:
                ReceiveJvsMessages(channel);
                SendJvsMessages(node, channel, true, length, command, false);
                Reply((byte)MDRS_JVSReply, 1);
                W8(0x18);
                W8(channel);
                W8(SenseLine(node));
                W8(0);
                break;
            case 0x0b:
            {
                int address = DmaBufferIn[1];
                int size = DmaBufferIn[2];
                Debug.WriteLine($"EEprom write {address:x8} {size:x8}");
                address %= _eeprom.Length;
                size = Math.Min(_eeprom.Length - address, size);
                new ReadOnlySpan<byte>(DmaBufferIn + 4, size).CopyTo(_eeprom.AsSpan(address));
                string path = GetEepromPath();
                if (path.Length != 0)
                {
                    try
                    {
                        File.WriteAllBytes(path, _eeprom);
                        Debug.WriteLine($"Saved EEPROM to {path}");
                    }
                    catch (IOException) { Trace.TraceWarning($"EEPROM SAVE FAILED to {path}"); }
                    catch (UnauthorizedAccessException) { Trace.TraceWarning($"EEPROM SAVE FAILED to {path}"); }
                }
                Reply((byte)MDRS_JVSReply, 1);
                WBytes(_eeprom.AsSpan(0, 4));
                break;
            }
            case 0x03:
            {
                int address = DmaBufferIn[1] % _eeprom.Length;
                Reply((byte)MDRS_JVSReply, (byte)(_eeprom.Length / 4));
                WBytes(_eeprom.AsSpan(address));
                break;
            }
            case 0x31:
                Reply((byte)MDRS_JVSReply, 5);
                W8(0x32);
                W8(0xff);
                W8(0xff);
                W8(0xff);
                W8(0);
                W8(0xff);
                byte value = 0xf9;
                if (MapleSettings.Naomi.DrivingSimSlave == 1)
                    value |= 2;
                else if (MapleSettings.Naomi.DrivingSimSlave == 2)
                    value |= 4;
                W8(value);
                W8(0xff);
                W32(0);
                W32(0);
                W32(0);
                break;
            case 0x01:
                Reply((byte)MDRS_JVSReply, 1);
                W8(2);
                W8(0);
                W8(0);
                W8(0);
                break;
            case 0x41:
                Debug.WriteLine("JVS: RS422 reset");
                if (_serialPipe is not null)
                    while (_serialPipe.Available() != 0)
                        _serialPipe.Read();
                break;
            case 0x47:
                Debug.WriteLine($"JVS: RS422 send {DmaBufferIn[4]:x2}");
                _serialPipe?.Write(DmaBufferIn[4]);
                break;
            case 0x4d:
                int available = _serialPipe is null ? 0 : Math.Min(_serialPipe.Available(), 0xfe);
                Debug.WriteLine($"JVS: RS422 receive {available} bytes");
                Reply((byte)MDRS_JVSReply, (byte)(1 + (available + 3) / 4));
                W8(0);
                W8(0);
                W8(0);
                W8((uint)(available == 0 ? 0xff : available));
                for (int i = 0; i < ((available + 3) / 4) * 4; i++)
                    W8(i >= available ? (byte)0 : _serialPipe!.Read());
                break;
            case 0x49:
            case 0x4b:
            case 0x4f:
                break;
            default:
                Debug.WriteLine($"JVS: Unknown 0x86 sub-command {subcode:x}");
                Reply((byte)MDRE_UnknownCmd);
                break;
        }
    }

    protected override void FirmwareLoaded(uint hash)
    {
        _hotd2p = hash == 0xa6784e26;
        _crazyMode = hash is 0xa7c50459 or 0xae841e36 || _hotd2p;
        for (int i = 0; i < 32; i++)
            _repeatRequests[i, 0] = 0;
    }

    internal override void Serialize(BinaryWriter writer)
    {
        base.Serialize(writer);
        writer.Write(_crazyMode);
        writer.Write(_hotd2p);
        writer.Write(System.Runtime.InteropServices.MemoryMarshal.CreateReadOnlySpan(ref _repeatRequests[0, 0], _repeatRequests.Length));
        foreach (uint length in _receiveLength)
            writer.Write(length);
        writer.Write(System.Runtime.InteropServices.MemoryMarshal.CreateReadOnlySpan(ref _receiveBuffer[0, 0], _receiveBuffer.Length));
        writer.Write(_eeprom);
        writer.Write((uint)IoBoards.Count);
        foreach (JvsIoBoard board in IoBoards)
            board.Serialize(writer);
    }

    internal override void Deserialize(BinaryReader reader, int version)
    {
        base.Deserialize(reader, version);
        _crazyMode = reader.ReadBoolean();
        _hotd2p = version >= 830 ? reader.ReadBoolean() : MapleSettings.Content.GameId == "hotd2p";
        reader.BaseStream.ReadExactly(System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref _repeatRequests[0, 0], _repeatRequests.Length));
        for (int i = 0; i < _receiveLength.Length; i++)
            _receiveLength[i] = reader.ReadUInt32();
        reader.BaseStream.ReadExactly(System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref _receiveBuffer[0, 0], _receiveBuffer.Length));
        if (version >= 818)
            reader.BaseStream.ReadExactly(_eeprom);
        uint boardCount = reader.ReadUInt32();
        if (version < 818)
        {
            Span<byte> obsolete = stackalloc byte[IntPtr.Size - sizeof(uint)];
            reader.BaseStream.ReadExactly(obsolete);
        }
        for (int i = 0; i < boardCount; i++)
            IoBoards[i].Deserialize(reader, version);
    }
}

internal abstract unsafe partial class JvsIoBoard
{
    private static short _rotX;
    private static short _rotY;

    protected virtual ushort ReadAnalogAxis(int player, int axis, bool inverted)
    {
        ushort value = axis is >= 0 and < 4 ? (ushort)(MapleConfiguration.InputState[player].FullAxes[axis] + 0x8000) : (ushort)0x8000;
        return inverted ? (ushort)(0xffff - value) : value;
    }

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
                        buttons[player] = ~MapleConfiguration.InputState[player].Keys;
#else
                    for (int i = 0; i < NaomiButtons.Length; i++)
                        for (int player = 0; player < 4; player++)
                            if ((MapleConfiguration.InputState[player].Keys & (1u << i)) == 0)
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
                                        var position = MapleConfiguration.InputState[Math.Min(player, MapleConfiguration.InputState.Length - 1)].AbsolutePosition;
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
                                    if (MapleArcadeDevices.Devices?.Inputs is { } game)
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
                                                ushort[] half = MapleConfiguration.InputState[playerNumber].HalfAxes;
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
                                ref var position = ref MapleConfiguration.InputState[FirstPlayer].RelativePosition;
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
                                    MapleArcadeDevices.Require().Print(input[i + 2 + b]);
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

    internal virtual void Serialize(BinaryWriter writer)
    {
        writer.Write(_nodeId);
        writer.Write(LightGunAsAnalog);
        foreach (int count in _coinCount)
            writer.Write(count);
    }

    internal virtual void Deserialize(BinaryReader reader, int version)
    {
        _nodeId = reader.ReadByte();
        LightGunAsAnalog = reader.ReadBoolean();
        if (version >= 841)
            for (int i = 0; i < _coinCount.Length; i++)
                _coinCount[i] = reader.ReadInt32();
        else
            Array.Clear(_coinCount);
    }
}

internal abstract partial class MapleRfidReaderWriter
{
    internal static MapleDevice Create() => new MapleRfidReaderWriterImpl();
}

internal sealed unsafe class MapleRfidReaderWriterImpl : MapleRfidReaderWriter
{
    private static readonly byte[] MushikingChipData = new byte[128]
    {
        0x12, 0x34, 0x56, 0x78, 0x31, 0x00, 0x86, 0x07, 0x00, 0x00, 0x00, 0x00, 0x04, 0xf6, 0x00, 0xAA,
        0x23, 0xFF, 0xFF, 0xFF, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x23, 0xFF, 0xFF, 0xFF,

        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
    };
    private static readonly byte[] Vf4CardData = new byte[128]
    {
        0x10, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 4, 0x6c, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0xff,
    };

    private readonly byte[] _cardData = new byte[128];
    private bool _d4Seen;
    private bool _cardInserted;
    private bool _cardLocked;
    private bool _transientData;

    internal override MapleDeviceType DeviceType => MapleDeviceType.RfidReaderWriter;

    private uint GetStatus()
    {
        uint status = 1;
        if (_cardInserted)
            status &= ~1u;
        if (_cardLocked)
            status |= 0x40;
        return status;
    }

    internal override uint RawDma(uint* input, uint inputLength, uint* output)
    {
        uint length = base.RawDma(input, inputLength, output);
        byte* bytes = (byte*)output;
        if (bytes[0] == 0xfe)
        {
            byte sender = bytes[1];
            bytes[1] = bytes[2];
            bytes[2] = sender;
        }
        return length;
    }

    protected override uint Dma(uint command)
    {
        switch (command)
        {
            case MDC_DeviceRequest:
            case MDC_AllStatusReq:
                W32(0x00100000);
                W32(0);
                W32(0);
                W32(0);
                W8(0xff);
                W8(0);
                WString("MAPLE/232C CONVERT BD", 30);
                WString("Produced By or Under License From SEGA ENTERPRISES,LTD.", 60);
                W16(0x0069);
                W16(0x0120);
                return command == MDC_DeviceRequest ? MDRS_DeviceStatus : MDRS_DeviceStatusAll;
            case MDCF_GetCondition:
                W32(0x00100000);
                return MDRS_DataTransfer;
            case 0xd0:
                _d4Seen = false;
                goto case 0x90;
            case 0x90:
            case 0x91:
            case 0xa0:
            case 0xd4:
            case 0xc1:
                W32(GetStatus());
                if (command == 0xd4)
                    _d4Seen = true;
                return 0xfe;
            case 0xa1:
                Debug.WriteLine($"RFID card read (data? {_d4Seen})");
                W32(GetStatus());
                WBytes(_cardData.AsSpan(0, _d4Seen ? _cardData.Length : 8));
                return 0xfe;
            case 0xd9:
                _cardLocked = true;
                W32(GetStatus());
                Debug.WriteLine($"RFID card {PlayerNumber} locked");
                return 0xfe;
            case 0xda:
                _cardLocked = false;
                _cardInserted = false;
                W32(GetStatus());
                Debug.WriteLine($"RFID card {PlayerNumber} unlocked");
                Sh4HostNotifications.Notify(Sh4HostNotifications.Translate("Card ejected"), 2000);
                return 0xfe;
            case 0xb1:
                W32(GetStatus());
                int offset = R8() * 4;
                int size = R8() * 4;
                Skip(2);
                Debug.WriteLine($"RFID card write: offset 0x{offset:x} len {size}");
                RBytes(_cardData.AsSpan(offset, Math.Min(size, _cardData.Length - offset)));
                SaveCard();
                return 0xfe;
            case 0xd1:
                int counter = R8();
                switch (counter)
                {
                    case 0x03: counter = 0; break;
                    case 0x0c: counter = 1; break;
                    case 0x30: counter = 2; break;
                    case 0xc0: counter = 3; break;
                    default:
                        Trace.TraceWarning($"Unknown counter selector {counter:x}");
                        counter = 0;
                        break;
                }
                Debug.WriteLine($"RFID decrement {counter}");
                _cardData[19 - counter]--;
                SaveCard();
                W32(GetStatus());
                return 0xfe;
            default:
                return base.Dma(command);
        }
    }

    internal override void OnSetup()
    {
        Array.Clear(_cardData);
        _transientData = false;
    }

    private string GetCardPath()
    {
        int player = MapleSettings.GgpoEnabled && !MapleSettings.ActAsServer ? 1 : PlayerNumber + 1;
        return MapleHostStorage.GetArcadeFlashPath() + "-p" + player + ".card";
    }

    [System.Runtime.InteropServices.DllImport("ucrtbase.dll", EntryPoint = "rand", CallingConvention = System.Runtime.InteropServices.CallingConvention.Cdecl)]
    private static extern int Rand();

    [System.Runtime.InteropServices.DllImport("ucrtbase.dll", EntryPoint = "srand", CallingConvention = System.Runtime.InteropServices.CallingConvention.Cdecl)]
    private static extern void Srand(uint seed);

    private void LoadCard()
    {
        if (_transientData)
            return;
        string path = GetCardPath();
        FileStream? stream = null;
        try { stream = File.OpenRead(path); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }

        if (stream is null)
        {
            string game = MapleSettings.Content.GameId;
            if (game.StartsWith("MKG TKOB", StringComparison.Ordinal))
            {
                MushikingChipData.CopyTo(_cardData, 0);
                for (int i = 0; i < 8; i++)
                    _cardData[i] = (byte)(Rand() & 0xff);
                uint mask = game is "MKG TKOB 2 JPN VER2.001-" or "MKG TKOB 4 JPN VER2.000-" ? 0x40u : 0u;
                _cardData[4] &= 0x3f;
                _cardData[4] |= (byte)mask;
                uint serial = ((uint)_cardData[4] << 24) | ((uint)_cardData[5] << 16) | ((uint)_cardData[6] << 8) | _cardData[7];
                uint key = ~serial;
                key = ((key >> 4) & 0x0f0f0f0f) | ((key << 4) & 0xf0f0f0f0);
                _cardData[8] = (byte)(key >> 24);
                _cardData[9] = (byte)(key >> 16);
                _cardData[10] = (byte)(key >> 8);
                _cardData[11] = (byte)key;
            }
            else
            {
                Vf4CardData.CopyTo(_cardData, 0);
                Srand((uint)DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                _cardData[2] = (byte)(Rand() & 0xff);
                _cardData[4] = (byte)(Rand() & 0xff);
                _cardData[5] = (byte)(Rand() & 0xff);
                _cardData[6] = (byte)(Rand() & 0xff);
                _cardData[7] = (byte)(Rand() & 0xff);
            }
            Debug.WriteLine($"Card P{PlayerNumber + 1} initialized");
        }
        else
        {
            using (stream)
            {
                Debug.WriteLine($"Loading card file from {path}");
                int count = 0;
                try
                {
                    count = stream.ReadAtLeast(_cardData, _cardData.Length, false);
                }
                catch (IOException)
                {
                }
                if (count != _cardData.Length)
                    Trace.TraceWarning($"Truncated or empty card file: {path}");
            }
        }
    }

    private void SaveCard()
    {
        if (_transientData)
            return;
        string path = GetCardPath();
        FileStream stream;
        try { stream = File.Create(path); }
        catch (IOException error)
        {
            Trace.TraceWarning($"Can't create card file {path}: errno {error.HResult}");
            return;
        }
        catch (UnauthorizedAccessException error)
        {
            Trace.TraceWarning($"Can't create card file {path}: errno {error.HResult}");
            return;
        }
        using (stream)
        {
            Debug.WriteLine($"Saving card file to {path}");
            try { stream.Write(_cardData); }
            catch (IOException) { Trace.TraceWarning($"Truncated write to file: {path}"); }
        }
    }

    internal override void Serialize(BinaryWriter writer)
    {
        base.Serialize(writer);
        writer.Write(_cardData);
        writer.Write(_d4Seen);
        writer.Write(_cardInserted);
        writer.Write(_cardLocked);
    }

    internal override void Deserialize(BinaryReader reader, int version)
    {
        base.Deserialize(reader, version);
        reader.BaseStream.ReadExactly(_cardData);
        _d4Seen = reader.ReadBoolean();
        _cardInserted = reader.ReadBoolean();
        _cardLocked = reader.ReadBoolean();
    }

    internal void InsertCard()
    {
        if (!_cardInserted)
        {
            _cardInserted = true;
            LoadCard();
        }
        else if (!_cardLocked)
        {
            _cardInserted = false;
            if (!_transientData)
                Array.Clear(_cardData);
        }
    }

    internal ReadOnlyMemory<byte> GetCardData()
    {
        LoadCard();
        return _cardData;
    }

    internal void SetCardData(ReadOnlySpan<byte> data)
    {
        data[.._cardData.Length].CopyTo(_cardData);
        _transientData = true;
    }
}

internal static partial class MapleConfiguration
{
    internal static void InsertRfidCard(int player)
    {
        MapleDevice? device = MapleInterface.Devices[1 + player, 5];
        if (device is not null && device.DeviceType == MapleDeviceType.RfidReaderWriter)
            ((MapleRfidReaderWriterImpl)device).InsertCard();
    }

    internal static void SetRfidCardData(int player, ReadOnlySpan<byte> data)
    {
        MapleDevice? device = MapleInterface.Devices[1 + player, 5];
        if (device is not null && device.DeviceType == MapleDeviceType.RfidReaderWriter)
            ((MapleRfidReaderWriterImpl)device).SetCardData(data);
    }

    internal static ReadOnlyMemory<byte>? GetRfidCardData(int player)
    {
        MapleDevice? device = MapleInterface.Devices[1 + player, 5];
        return device is not null && device.DeviceType == MapleDeviceType.RfidReaderWriter
            ? ((MapleRfidReaderWriterImpl)device).GetCardData() : null;
    }
}
