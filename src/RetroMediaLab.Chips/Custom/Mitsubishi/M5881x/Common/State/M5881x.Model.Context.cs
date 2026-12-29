using System.IO;
using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Contracts;
using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Enums;
namespace RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Services;

internal abstract partial class M5881xModel
{
    /// <summary>Capture complète de l'état fonctionnel, indépendante de toute machine.</summary>
    internal byte[] CaptureState()
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(1);
        writer.Write(LeftY);
        writer.Write(RightY);
        writer.Write(_ballX);
        writer.Write(_ballY);
        writer.Write(_leftScore);
        writer.Write(_rightScore);
        writer.Write(_serveFrames);
        writer.Write(_blinkFrames);
        writer.Write(_obstacleBounces);
        writer.Write(_wallAudio);
        writer.Write(_scoreAudio);
        writer.Write(_paddleAudio);
        writer.Write(_wallPhase);
        writer.Write(_scorePhase);
        writer.Write(_paddlePhase);
        writer.Write(_targetPosition);
        writer.Write(_targetDirection);
        writer.Write(_velocityX);
        writer.Write(_velocityY);
        writer.Write(_running);
        writer.Write(_moving);
        writer.Write(_spawning);
        writer.Write(_serveFromLeft);
        writer.Write(_resetPressed);
        writer.Write(_goalEntered);
        writer.Write(_firePressed);
        writer.Write(_shootingMode);
        foreach (var value in _audio) writer.Write(value);
        writer.Write((int)_switches.Game);
        writer.Write(_switches.Doubles); writer.Write(_switches.SmallLeftPaddle); writer.Write(_switches.SmallRightPaddle); writer.Write(_switches.FastBall);
        _random.Write(writer);
        return stream.ToArray();
    }

    /// <summary>Valide le contexte avant de remplacer l'état courant.</summary>
    internal void RestoreState(ReadOnlySpan<byte> context)
    {
        using var stream = new MemoryStream(context.ToArray(), writable: false);
        using var reader = new BinaryReader(stream);
        if (reader.ReadInt32() != 1) throw new InvalidDataException();
        var savedLeftY = reader.ReadInt32();
        var savedRightY = reader.ReadInt32();
        var savedballX = reader.ReadInt32();
        var savedballY = reader.ReadInt32();
        var savedleftScore = reader.ReadInt32();
        var savedrightScore = reader.ReadInt32();
        var savedserveFrames = reader.ReadInt32();
        var savedblinkFrames = reader.ReadInt32();
        var savedobstacleBounces = reader.ReadInt32();
        var savedwallAudio = reader.ReadInt32();
        var savedscoreAudio = reader.ReadInt32();
        var savedpaddleAudio = reader.ReadInt32();
        var savedwallPhase = reader.ReadInt32();
        var savedscorePhase = reader.ReadInt32();
        var savedpaddlePhase = reader.ReadInt32();
        var savedtargetPosition = reader.ReadInt32();
        var savedtargetDirection = reader.ReadInt32();
        var savedvelocityX = reader.ReadDouble();
        if (!double.IsFinite(savedvelocityX)) throw new InvalidDataException();
        var savedvelocityY = reader.ReadDouble();
        if (!double.IsFinite(savedvelocityY)) throw new InvalidDataException();
        var savedrunning = reader.ReadBoolean();
        var savedmoving = reader.ReadBoolean();
        var savedspawning = reader.ReadBoolean();
        var savedserveFromLeft = reader.ReadBoolean();
        var savedresetPressed = reader.ReadBoolean();
        var savedgoalEntered = reader.ReadBoolean();
        var savedfirePressed = reader.ReadBoolean();
        var savedshootingMode = reader.ReadBoolean();
        var savedaudio = new short[_audio.Length];
        for (var index = 0; index < savedaudio.Length; index++) savedaudio[index] = reader.ReadInt16();
        var savedSwitches = new M5881xSwitches((M5881xGame)reader.ReadInt32(), reader.ReadBoolean(), reader.ReadBoolean(), reader.ReadBoolean(), reader.ReadBoolean());
        if (savedSwitches.Game is < M5881xGame.Volleyball or > M5881xGame.Shooting) throw new InvalidDataException();
        var savedRandom = M5881xRandom.Read(reader);
        if (stream.Position != stream.Length) throw new InvalidDataException();
        LeftY = savedLeftY;
        RightY = savedRightY;
        _ballX = savedballX;
        _ballY = savedballY;
        _leftScore = savedleftScore;
        _rightScore = savedrightScore;
        _serveFrames = savedserveFrames;
        _blinkFrames = savedblinkFrames;
        _obstacleBounces = savedobstacleBounces;
        _wallAudio = savedwallAudio;
        _scoreAudio = savedscoreAudio;
        _paddleAudio = savedpaddleAudio;
        _wallPhase = savedwallPhase;
        _scorePhase = savedscorePhase;
        _paddlePhase = savedpaddlePhase;
        _targetPosition = savedtargetPosition;
        _targetDirection = savedtargetDirection;
        _velocityX = savedvelocityX;
        _velocityY = savedvelocityY;
        _running = savedrunning;
        _moving = savedmoving;
        _spawning = savedspawning;
        _serveFromLeft = savedserveFromLeft;
        _resetPressed = savedresetPressed;
        _goalEntered = savedgoalEntered;
        _firePressed = savedfirePressed;
        _shootingMode = savedshootingMode;
        savedaudio.CopyTo(_audio, 0);
        _switches = savedSwitches; _random = savedRandom;
        DrawFrame();
    }
}
