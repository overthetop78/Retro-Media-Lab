using System.IO;
using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Contracts;
using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Enums;
namespace RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Services;
public sealed partial class M5881x
{
    public byte[] CaptureState()
    {
        using var stream = new MemoryStream(); using var writer = new BinaryWriter(stream);
        writer.Write(1); writer.Write((int)_variant);
        writer.Write((int)_input.Switches.Game); writer.Write(_input.Switches.Doubles);
        writer.Write(_input.Switches.SmallLeftPaddle); writer.Write(_input.Switches.SmallRightPaddle); writer.Write(_input.Switches.FastBall);
        writer.Write(_input.ResetPressed); writer.Write(_input.LeftDirection); writer.Write(_input.RightDirection);
        writer.Write(_input.LeftPosition); writer.Write(_input.RightPosition); writer.Write(_input.FirePressed);
        writer.Write(_model.CaptureState()); return stream.ToArray();
    }
    public void RestoreState(ReadOnlySpan<byte> context)
    {
        using var stream = new MemoryStream(context.ToArray(), false); using var reader = new BinaryReader(stream);
        if (reader.ReadInt32() != 1 || reader.ReadInt32() != (int)_variant) throw new InvalidDataException();
        var switches = new M5881xSwitches((M5881xGame)reader.ReadInt32(), reader.ReadBoolean(), reader.ReadBoolean(), reader.ReadBoolean(), reader.ReadBoolean());
        var input = new M5881xInput(switches, reader.ReadBoolean(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadUInt16(), reader.ReadUInt16(), reader.ReadBoolean());
        if (switches.Game is < M5881xGame.Volleyball or > M5881xGame.Shooting || input.LeftDirection is < -1 or > 1 || input.RightDirection is < -1 or > 1) throw new InvalidDataException();
        _model.RestoreState(context[(int)stream.Position..]); _input = input;
    }
}
