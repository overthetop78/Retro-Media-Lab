using RetroMediaLab.Audio.Contracts;
using RetroMediaLab.MediaEngine.Contracts;
using RetroMediaLab.AudioPresentation.MechanicalSounds.Contracts;
using RetroMediaLab.AudioPresentation.MechanicalSounds.Functions;
using C = RetroMediaLab.MediaEngine.Constants.MechanicalSoundConstants;

namespace RetroMediaLab.AudioPresentation.MechanicalSounds;

/// <summary>Restitution du mécanisme, sans accès aux commandes du lecteur.</summary>
internal sealed class MechanicalAudioRenderer(string device) : IMechanicalAudioRenderer
{
    private readonly object _sync = new();
    private readonly string _device = device;
    private readonly Queue<MediaDriveSoundEvent> _events = new();
    private readonly List<(MediaDriveSoundEvent Sound, long Offset)> _seekVoices = [];
    private string? _profile;
    private double _volumePercent;
    private bool _soundEnabled;
    private bool _audibleMotor;
    private bool _motorRunning;
    private long _motorOffset;
    private long _eventOffset;
    private string _tapeOperation = C.None;
    private long _tapeOffset;

    public bool HasPendingAudio { get { lock (_sync) return _soundEnabled && (_tapeOperation != C.None || _events.Count > 0 || _seekVoices.Count > 0 || _audibleMotor || _motorRunning); } }

    public void SetMotor(bool running)
    {
        lock (_sync)
        {
            if (_motorRunning == running) return;
            _motorRunning = running;
            if (running) { _audibleMotor = _soundEnabled; _motorOffset = 0; }
            else Enqueue(new MediaDriveSoundEvent(C.Stop));
        }
    }

    public void Enqueue(string operation, int distance = 1, int direction = 1, int cylinder = -1)
    {
        lock (_sync) Enqueue(new MediaDriveSoundEvent(operation, distance, direction, cylinder));
    }

    public void Reset()
    {
        lock (_sync) { _motorRunning = false; ClearAudio(); }
    }

    public void SetTapeOperation(string operation)
    {
        if (_device != C.Tape) throw new InvalidOperationException();
        if (operation is not (C.None or C.Insert or C.Eject or C.Stop or C.Pause or C.Play or C.Record or C.FastForward or C.Rewind))
            throw new ArgumentOutOfRangeException(nameof(operation));
        lock (_sync)
        {
            if (operation is C.Play or C.Record or C.FastForward or C.Rewind)
            {
                if (_tapeOperation == operation) return;
                _tapeOperation = operation;
                _tapeOffset = 0;
            }
            else
            {
                if (operation is not (C.Insert or C.Pause)) { _tapeOperation = C.None; _tapeOffset = 0; }
                _events.Clear();
                _eventOffset = 0;
                if (operation != C.None) Enqueue(new(operation));
            }
        }
    }

    public void Configure(string? profile, double volumePercent, bool soundEnabled, bool motorRunning)
    {
        if (!double.IsFinite(volumePercent) || volumePercent is < 0 or > C.MaximumVolumePercent) throw new ArgumentOutOfRangeException(nameof(volumePercent));
        lock (_sync)
        {
            _profile = profile;
            _volumePercent = volumePercent;
            if (!_soundEnabled && soundEnabled && motorRunning)
            {
                _audibleMotor = true;
                _motorOffset = 0;
            }
            _soundEnabled = soundEnabled;
            if (!soundEnabled) ClearAudio();
        }
    }

    private void Enqueue(MediaDriveSoundEvent sound)
    {
        if (!_soundEnabled) return;
        if (sound.Operation == C.Seek)
        {
            if (_seekVoices.Count == C.MaximumConcurrentSeekSounds) _seekVoices.RemoveAt(0);
            _seekVoices.Add((sound, 0));
        }
        else _events.Enqueue(sound);
    }

    private void ClearAudio()
    {
        _tapeOperation = C.None;
        _tapeOffset = 0;
        _events.Clear();
        _seekVoices.Clear();
        _audibleMotor = false;
        _eventOffset = 0;
        _motorOffset = 0;
    }

    public short[] RenderAudio(int sampleRate, int sampleCount, MediaDriveState state)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sampleRate);
        ArgumentOutOfRangeException.ThrowIfNegative(sampleCount);
        lock (_sync)
        {
            if (_device == C.Tape)
            {
                var tape = new short[sampleCount];
                if (!_soundEnabled) return tape;
                var position = 0;
                while (_events.TryPeek(out var action) && position < sampleCount)
                {
                    var frames = (long)Math.Ceiling(sampleRate * MechanicalSoundFunctions.Duration(_device, _profile, action.Operation));
                    var count = (int)Math.Min(sampleCount - position, Math.Max(0, frames - _eventOffset));
                    MechanicalSoundFunctions.Render(_device, action.Operation, sampleRate, count, _eventOffset, _profile, _volumePercent)
                        .CopyTo(tape, position);
                    position += count;
                    _eventOffset += count;
                    if (_eventOffset >= frames) { _events.Dequeue(); _eventOffset = 0; }
                }
                if (_tapeOperation != C.None && position < sampleCount)
                {
                    MechanicalSoundFunctions.Render(_device, _tapeOperation, sampleRate, sampleCount - position, _tapeOffset, _profile, _volumePercent)
                        .CopyTo(tape, position);
                    _tapeOffset += sampleCount - position;
                }
                return tape;
            }
            var mixed = new double[sampleCount];
            if (!_soundEnabled) return new short[sampleCount];
            var destination = 0;
            while (destination < sampleCount)
            {
                var count = sampleCount - destination;
                var playMotor = _audibleMotor;
                if (_events.TryPeek(out var sound))
                {
                    if (_eventOffset == 0 && sound.Operation == C.Stop)
                    {
                        _audibleMotor = false;
                        playMotor = false;
                    }
                    var duration = MechanicalSoundFunctions.Duration(_device, _profile, sound.Operation, sound.Distance, sound.Direction, sound.Cylinder);
                    var frames = checked((long)Math.Ceiling(duration * sampleRate));
                    count = (int)Math.Min(count, Math.Max(0, frames - _eventOffset));
                    if (count > 0)
                    {
                        Mix(MechanicalSoundFunctions.Render(_device, sound.Operation, sampleRate, count, _eventOffset,
                            _profile, _volumePercent, sound.Distance, sound.Direction, sound.Cylinder));
                        _eventOffset += count;
                    }
                    if (_eventOffset >= frames)
                    {
                        _events.Dequeue();
                        _eventOffset = 0;
                    }
                }
                if (count == 0) continue;
                if (playMotor)
                {
                    var operation = state.Writing ? C.Write : state.Reading ? C.Read : C.Motor;
                    Mix(MechanicalSoundFunctions.Render(_device, operation, sampleRate, count, _motorOffset, _profile, _volumePercent));
                    _motorOffset += count;
                }
                // Une nouvelle commande peut commencer pendant la résonance du mouvement précédent.
                // Les sons ne doivent pas attendre dans une file après la fin des accès matériels.
                for (var voice = _seekVoices.Count - 1; voice >= 0; voice--)
                {
                    var (seek, offset) = _seekVoices[voice];
                    var frames = checked((long)Math.Ceiling(MechanicalSoundFunctions.Duration(_device, _profile,
                        seek.Operation, seek.Distance, seek.Direction, seek.Cylinder) * sampleRate));
                    var remaining = (int)Math.Min(count, Math.Max(0, frames - offset));
                    if (remaining > 0)
                        Mix(MechanicalSoundFunctions.Render(_device, seek.Operation, sampleRate, remaining, offset,
                            _profile, _volumePercent, seek.Distance, seek.Direction, seek.Cylinder));
                    offset += count;
                    if (offset >= frames) _seekVoices.RemoveAt(voice);
                    else _seekVoices[voice] = (seek, offset);
                }
                destination += count;
            }
            return MechanicalSoundFunctions.ProtectMix(mixed);

            void Mix(short[] samples)
            {
                for (var index = 0; index < samples.Length; index++) mixed[destination + index] += samples[index];
            }
        }
    }
}
