using System.IO;
using RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Contracts;
using RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Enums;
namespace RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Services;
public sealed partial class M58820P
{
    /// <summary>Capture l'état fonctionnel complet sans référence à une machine.</summary>
    public byte[] CaptureState()
    {
        using var stream = new MemoryStream(); using var writer = new BinaryWriter(stream);
        writer.Write(1);
        writer.Write(_remainingFrames);
        writer.Write(_frame);
        writer.Write(_scroll);
        writer.Write(_audioPhase);
        writer.Write(_endToneFrames);
        writer.Write(_noise);
        writer.Write(_running);
        writer.Write(_startPressed);
        foreach (var value in _audio) writer.Write(value);
        foreach (var value in _scores) writer.Write(value);
        foreach (var value in _crashFrames) writer.Write(value);
        foreach (var value in _playerX) writer.Write(value);
        writer.Write((int)_input.Course); writer.Write((int)_input.Speed);
        writer.Write(_input.Zigzag); writer.Write(_input.GuardRailCollision); writer.Write(_input.BadRoad); writer.Write(_input.DenseTraffic);
        writer.Write(_input.LeftSteering); writer.Write(_input.RightSteering); writer.Write(_input.HighGear); writer.Write(_input.StartPressed);
        foreach (var car in _traffic) { writer.Write(car.X); writer.Write(car.Y); writer.Write(car.Direction); }
        _random.Write(writer);
        return stream.ToArray();
    }
    public void RestoreState(ReadOnlySpan<byte> context)
    {
        using var stream = new MemoryStream(context.ToArray(), false); using var reader = new BinaryReader(stream);
        if (reader.ReadInt32() != 1) throw new InvalidDataException();
        var savedremainingFrames = reader.ReadInt32();
        var savedframe = reader.ReadInt32();
        var savedscroll = reader.ReadInt32();
        var savedaudioPhase = reader.ReadInt32();
        var savedendToneFrames = reader.ReadInt32();
        var savednoise = reader.ReadUInt32();
        var savedrunning = reader.ReadBoolean();
        var savedstartPressed = reader.ReadBoolean();
        var savedaudio = new short[_audio.Length];
        for (var index = 0; index < savedaudio.Length; index++) savedaudio[index] = reader.ReadInt16();
        var savedscores = new int[_scores.Length];
        for (var index = 0; index < savedscores.Length; index++) savedscores[index] = reader.ReadInt32();
        var savedcrashFrames = new int[_crashFrames.Length];
        for (var index = 0; index < savedcrashFrames.Length; index++) savedcrashFrames[index] = reader.ReadInt32();
        var savedplayerX = new int[_playerX.Length];
        for (var index = 0; index < savedplayerX.Length; index++) savedplayerX[index] = reader.ReadInt32();
        var savedInput = new M58820PInput((M58820PCourse)reader.ReadInt32(), (M58820PSpeed)reader.ReadInt32(), reader.ReadBoolean(), reader.ReadBoolean(), reader.ReadBoolean(), reader.ReadBoolean(), reader.ReadInt16(), reader.ReadInt16(), reader.ReadBoolean(), reader.ReadBoolean());
        if (savedInput.Course is < M58820PCourse.Wide or > M58820PCourse.TwoPlayers || savedInput.Speed is < M58820PSpeed.Low or > M58820PSpeed.High) throw new InvalidDataException();
        var traffic = new TrafficCar[_traffic.Length];
        for (var index = 0; index < traffic.Length; index++) traffic[index] = new TrafficCar { X = reader.ReadInt32(), Y = reader.ReadInt32(), Direction = reader.ReadInt32() };
        var random = M58820PRandom.Read(reader);
        if (stream.Position != stream.Length) throw new InvalidDataException();
        _remainingFrames = savedremainingFrames;
        _frame = savedframe;
        _scroll = savedscroll;
        _audioPhase = savedaudioPhase;
        _endToneFrames = savedendToneFrames;
        _noise = savednoise;
        _running = savedrunning;
        _startPressed = savedstartPressed;
        savedaudio.CopyTo(_audio, 0);
        savedscores.CopyTo(_scores, 0);
        savedcrashFrames.CopyTo(_crashFrames, 0);
        savedplayerX.CopyTo(_playerX, 0);
        _input = savedInput; traffic.CopyTo(_traffic, 0); _random = random;
        DrawFrame();
    }
}
