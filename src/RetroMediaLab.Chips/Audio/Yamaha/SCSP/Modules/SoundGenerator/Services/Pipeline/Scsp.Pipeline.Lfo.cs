namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    private void InitializePipelineLfoTables()
    {
        unchecked
        {
            int i;

            for (i = 0; i < PipelineLfoPhaseCount; i++)
            {
                if (i < PipelineLfoPhaseCount / 2)
                    _plfoSawTable[i] = (sbyte)(i);
                else
                    _plfoSawTable[i] = (sbyte)(-PipelineLfoPhaseCount + i);
            }

            for (i = 0; i < PipelineLfoPhaseCount; i++)
            {
                if (i < PipelineLfoPhaseCount / 2)
                    _plfoSquareTable[i] = sbyte.MaxValue;
                else
                    _plfoSquareTable[i] = sbyte.MinValue;
            }

            for (i = 0; i < PipelineLfoPhaseCount; i++)
            {
                if (i < PipelineLfoPhaseCount / 4)
                    _plfoTriTable[i] = (sbyte)(i * 2);
                else if (i < PipelineLfoPhaseCount * 3 / 4)
                    _plfoTriTable[i] = (sbyte)(PipelineLfoPhaseMask - (i * 2));
                else
                    _plfoTriTable[i] = (sbyte)((i * 2) - PipelineLfoPhaseCount * 2);
            }

            for (i = 0; i < PipelineLfoPhaseCount; i++)
            {
                _plfoNoiseTable[i] = (sbyte)(_registers.NextRandom() & PipelineLfoPhaseMask);
            }

            for (i = 0; i < PipelineLfoPhaseCount; i++)
            {
                _alfoSawTable[i] = (byte)(i);
            }

            for (i = 0; i < PipelineLfoPhaseCount; i++)
            {
                if (i < PipelineLfoPhaseCount / 2)
                    _alfoSquareTable[i] = (byte)(0);
                else
                    _alfoSquareTable[i] = byte.MaxValue;
            }

            for (i = 0; i < PipelineLfoPhaseCount; i++)
            {
                if (i < PipelineLfoPhaseCount / 2)
                    _alfoTriTable[i] = (byte)(i * 2);
                else
                    _alfoTriTable[i] = (byte)(PipelineLfoPhaseMask - (i * 2));
            }

            for (i = 0; i < PipelineLfoPhaseCount; i++)
            {
                _alfoNoiseTable[i] = (byte)(_registers.NextRandom() & PipelineLfoPhaseMask);
            }
        }
    }
}
