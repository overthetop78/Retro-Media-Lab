using System.Runtime.ExceptionServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal sealed unsafe partial class Aica
{
    internal void ClearMemory()
    {
        Memory.ClearMemory();
        _midiInputFifo.Clear();
    }

    internal void Init()
    {
        ClearMemory();
        Rtc.Init();

        SoundGenerator.Init();
        Dsp.Init();
        Arm.Init();
        ResynchronizeMainInterrupt();
    }

    internal void Reset(bool hard)
    {
        if (hard)
        {
            ClearMemory();
            Dsp.Term();
            SoundGenerator.Init();
            Dsp.Init();
        }

        for (uint i = 0; i < Timers.Length; i++)
            Timers[i].Init(Memory.Registers, i);

        Rtc.Reset(hard);
        Port.ResetControlRegisters();
        Arm.Reset();
        ResynchronizeMainInterrupt();
    }

    internal void Term()
    {
        Exception? failure = null;
        try
        {
            Arm.Term();
        }
        catch (Exception error) { failure = error; }
        finally
        {
            try
            {
                Dsp.Term();
            }
            catch (Exception error)
            {
                failure = failure is null ? error : new AggregateException(failure, error);
            }
            finally
            {
                try { Memory.SetMidiReceiver(null); }
                catch (Exception error)
                {
                    failure = failure is null ? error : new AggregateException(failure, error);
                }
            }
        }
        if (failure is not null)
            ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
