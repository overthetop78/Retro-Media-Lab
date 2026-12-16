using System.Text.Json;
using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Contracts;
using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Enums;
using RetroMediaLab.Chips.Controllers.WesternDigital.WD177x.Services;

namespace RetroMediaLab.Chips.Tests.Controllers.WesternDigital.WD177x;

public sealed class StateTests
{
    [Theory]
    [InlineData(false, Wd177xModel.Wd1770)]
    [InlineData(true, Wd177xModel.Wd1770)]
    [InlineData(false, Wd177xModel.Wd1772)]
    [InlineData(true, Wd177xModel.Wd1772)]
    public void ReadResumesAfterReinjectingAnEarlierState(bool mfm, Wd177xModel model)
    {
        var reference = new PinFixture(mfm, model);
        var restored = new PinFixture(mfm, model);
        foreach (var rig in new[] { reference, restored })
        {
            rig.Command(0x88);
            rig.FeedId();
            rig.FeedBytes(Enumerable.Repeat((byte)(mfm ? 0x4e : 0xff), mfm ? 22 : 11));
            rig.Advance(3);
        }
        ReinjectAfterChangingTheController(reference.Chip, restored.Chip);
        var data = Enumerable.Range(0, 128).Select(value => (byte)(value ^ 0x96)).ToArray();
        foreach (var rig in new[] { reference, restored })
        {
            rig.FeedField(0xfb, data);
            rig.Advance(1024);
        }
        Assert.Equal(data, reference.Read);
        Assert.Equal(reference.Read, restored.Read);
        Assert.Equal(Serialize(reference.Chip), Serialize(restored.Chip));
    }

    [Theory]
    [InlineData(false, Wd177xModel.Wd1770)]
    [InlineData(true, Wd177xModel.Wd1770)]
    [InlineData(false, Wd177xModel.Wd1772)]
    [InlineData(true, Wd177xModel.Wd1772)]
    public void WriteResumesWithTheSamePulseTimesAndBytes(bool mfm, Wd177xModel model)
    {
        var reference = new PinFixture(mfm, model);
        var restored = new PinFixture(mfm, model);
        foreach (var rig in new[] { reference, restored })
        {
            foreach (var value in Enumerable.Range(0, 128)) rig.Write.Enqueue((byte)value);
            rig.Command(0xa8);
            rig.FeedId();
            for (var clock = 0; clock < 20_000 && !rig.Chip.WriteGate; clock++) rig.Tick();
            rig.Advance(17);
        }
        Assert.True(reference.Chip.WriteGate);
        ReinjectAfterChangingTheController(reference.Chip, restored.Chip);
        var referenceEdges = new List<(ulong, bool)>();
        var restoredEdges = new List<(ulong, bool)>();
        reference.Chip.WriteDataChanged += (time, level) => referenceEdges.Add((time, level));
        restored.Chip.WriteDataChanged += (time, level) => restoredEdges.Add((time, level));
        reference.Advance(90_000);
        restored.Advance(90_000);
        Assert.False(reference.Chip.Active);
        Assert.Equal(128L, reference.Chip.DataBytesWritten);
        Assert.Equal(referenceEdges, restoredEdges);
        Assert.Equal(reference.Written, restored.Written);
        Assert.Equal(Serialize(reference.Chip), Serialize(restored.Chip));
    }

    private static void ReinjectAfterChangingTheController(Wd177x reference, Wd177x restored)
    {
        var bytes = Serialize(reference);
        var snapshot = JsonSerializer.Deserialize<Wd177xState>(bytes)!;
        restored.Write(0, 0xd0);
        restored.Advance(37);
        var notifications = 0;
        restored.NmiChanged = _ => notifications++;
        restored.DriveSignalsChanged += () => notifications++;
        restored.WriteDataChanged += (_, _) => notifications++;
        restored.RestoreState(snapshot);
        Assert.Equal(0, notifications);
        Assert.Equal(bytes, Serialize(restored));
    }

    private static byte[] Serialize(Wd177x chip) => JsonSerializer.SerializeToUtf8Bytes(chip.CaptureState());

    [Theory]
    [InlineData(Wd177xModel.Wd1770)]
    [InlineData(Wd177xModel.Wd1772)]
    public void InvalidStatesAreRejectedAtomically(Wd177xModel model)
    {
        var chip = new Wd177x(model);
        var state = chip.CaptureState();
        var before = Serialize(chip);
        Func<Wd177xState, Wd177xState>[] mutations =
        [
            s => s with { FormatVersion = 0 },
            s => s with { Model = (Wd177xModel)99 },
            s => s with { Clock = 0 },
            s => s with { Id = [] },
            s => s with { Reader = null! },
            s => s with { Writer = null! },
            s => s with { Phase = (Wd177xPhase)99 },
            s => s with { BusRegister = -1 },
            s => s with { BusRegister = 4 },
            s => s with { Timer = -1 },
            s => s with { IdOffset = -1 },
            s => s with { IdOffset = 7 },
            s => s with { Remaining = -2 },
            s => s with { Remaining = 1025 },
            s => s with { SearchBytes = -1 },
            s => s with { SearchBytes = 44 },
            s => s with { WriteGapBytes = -1 },
            s => s with { WriteGapBytes = 24 },
            s => s with { Reader = s.Reader with { DoubleDensity = !s.Writer.DoubleDensity } },
            s => s with { Reader = s.Reader with { WordBits = -1 } },
            s => s with { Reader = s.Reader with { WordBits = 16 } },
            s => s with { Reader = s.Reader with { SampleCountdown = -1 } },
            s => s with { Reader = s.Reader with { SampleCountdown = 33 } },
            s => s with { Reader = s.Reader with { Sampling = true, SampleCountdown = 0 } },
            s => s with { Reader = s.Reader with { A1Run = -1 } },
            s => s with { Reader = s.Reader with { A1Run = 4 } },
            s => s with { Reader = s.Reader with { C2Run = -1 } },
            s => s with { Reader = s.Reader with { C2Run = 4 } },
            s => s with { Reader = s.Reader with { Shift = 1 } },
            s => s with { Writer = s.Writer with { RemainingCells = -1 } },
            s => s with { Writer = s.Writer with { RemainingCells = 33 } },
            s => s with { Writer = s.Writer with { DataHistory = -1 } },
            s => s with { Writer = s.Writer with { DataHistory = 4 } },
            s => s with { Writer = s.Writer with { RemainingCells = 1 } },
            s => s with { Writer = s.Writer with { WriteData = true } },
            s => s with { Writer = s.Writer with { RisingEdge = 1 } },
            s => s with { Writer = s.Writer with { FallingEdge = 1 } },
            s => s with { WriteProtected = true, Phase = Wd177xPhase.WriteLead, Writer = s.Writer with { Gate = true } },
            s => s with { Reset = true, Phase = Wd177xPhase.WriteLead, Writer = s.Writer with { Gate = true } },
            s => s with { Phase = Wd177xPhase.ReadId, IdOffset = 6 },
            s => s with { Phase = Wd177xPhase.ReadData, Remaining = 0 },
            s => s with { Phase = Wd177xPhase.ReadDataCrc, Remaining = 0 },
            s => s with { Phase = Wd177xPhase.ReadDataCrc, Remaining = 3 }
        ];
        Assert.Throws<ArgumentNullException>(() => chip.RestoreState(null!));
        foreach (var mutate in mutations)
        {
            Assert.Throws<ArgumentException>(() => chip.RestoreState(mutate(state)));
            Assert.Equal(before, Serialize(chip));
        }
        foreach (var phase in Enum.GetValues<Wd177xPhase>())
        {
            if (phase is Wd177xPhase.WriteGap or Wd177xPhase.WriteLead or Wd177xPhase.WriteMark
                or Wd177xPhase.WriteData or Wd177xPhase.WriteCrc
                or Wd177xPhase.WriteTail or Wd177xPhase.WriteFinish
                or Wd177xPhase.WriteTrack)
                continue;

            var invalid = state with
            {
                Phase = phase,
                Writer = state.Writer with { Gate = true }
            };
            Assert.Throws<ArgumentException>(() => chip.RestoreState(invalid));
            Assert.Equal(before, Serialize(chip));
        }
    }


    [Theory]
    [InlineData(false, Wd177xModel.Wd1770)]
    [InlineData(true, Wd177xModel.Wd1770)]
    [InlineData(false, Wd177xModel.Wd1772)]
    [InlineData(true, Wd177xModel.Wd1772)]
    public void TrackWriteResumesWithTheSamePulseTimes(bool mfm, Wd177xModel model)
    {
        var reference = new PinFixture(mfm, model);
        var restored = new PinFixture(mfm, model);
        foreach (var rig in new[] { reference, restored })
        {
            for (int i = 0; i < 2048; i++) rig.Write.Enqueue((byte)(i % 7 == 0 ? 0xf7 : i));
            rig.Command(0xf8);
            rig.Advance(3 * 16 * (mfm ? 16 : 32));
            rig.Index();
            rig.Advance(17);
            Assert.True(rig.Chip.WriteGate);
        }
        ReinjectAfterChangingTheController(reference.Chip, restored.Chip);
        var actual = new List<(ulong, bool)>();
        var expected = new List<(ulong, bool)>();
        reference.Chip.WriteDataChanged += (time, high) => expected.Add((time, high));
        restored.Chip.WriteDataChanged += (time, high) => actual.Add((time, high));
        foreach (var rig in new[] { reference, restored }) { rig.Advance(10000); rig.Index(); }
        Assert.False(reference.Chip.Active);
        Assert.Equal(expected, actual);
        Assert.Equal(reference.Written, restored.Written);
        Assert.Equal(Serialize(reference.Chip), Serialize(restored.Chip));
    }
}
