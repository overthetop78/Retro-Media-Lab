
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Cycle
    {
        public Span<int> ChannelVolumes => _channelVolumes;

        public Cycle() => Reset(Ym2413);
        public void Reset(uint type)
        {
            if (type > Ym2413B) throw new ArgumentOutOfRangeException(nameof(type));
            ResetState(_state, type);
        }
        /// <summary>Avance un cycle ; buffer[0] reçoit la sortie mélodique, buffer[1] la sortie rythmique.</summary>
        public void Clock(Span<int> buffer)
        {
            if (buffer.Length < ClockOutputCount) throw new ArgumentException(null, nameof(buffer));
            AdvanceClockCycle(_state, buffer);
        }
        public void Write(uint port, byte data) => WritePort(_state, port, data);


    }
}
