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

    public override void Serialize(BinaryWriter writer)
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

    public override void Deserialize(BinaryReader reader, int version)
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
            Parent.Machine.Haptics.SetSpring(0, _springSat, _springSpeed);
            Parent.Machine.Haptics.SetTorque(0, _torque);
            Parent.Machine.Haptics.SetDamper(0, _damper, _damper / 2f);
        }
        else
        {
            Parent.Machine.Haptics.StopAll(0);
        }
    }

    internal void SetTokyoBusMode(bool enable) => _tokyoBus = enable;

    protected override byte Process(byte input)
    {
        input = (byte)~input;
        Parent.Machine.NetworkOutput.Output("m3ffb", input);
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
                Parent.Machine.Haptics.StopAll(0);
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
                            Parent.Machine.Haptics.SetSpring(0, _springSat, _springSpeed);
                        }
                    }
                    else if (input is >= 0x80 and <= 0xbf)
                    {
                        float value = (input & 0x3f) / 63f * _motorPower / 2f;
                        Parent.Machine.Haptics.SetSine(0, value, 25f, 650);
                    }
                    else if (input is >= 0xe0 and <= 0xef)
                    {
                        _torque = (input < 0xe8 ? 0xe0 - input : input - 0xe8) / 7f;
                        Parent.Machine.Haptics.SetTorque(0, _torque);
                    }
                    else if ((input & 0xf0) == 0xc0)
                    {
                        byte value = (byte)((_damperHigh << 4) | (input & 0xf));
                        _damper = Math.Abs(value - 0x80) / 128f * _motorPower;
                        Parent.Machine.Haptics.SetDamper(0, _damper, _damper / 2f);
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
