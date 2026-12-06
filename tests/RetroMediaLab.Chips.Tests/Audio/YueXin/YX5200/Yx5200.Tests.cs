using RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Enums;
using System.Buffers.Binary;
using System.IO;
using RetroMediaLab.Chips.Audio.Common.Resampling;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Services;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;
namespace RetroMediaLab.Chips.Tests.Audio.YueXin.YX5200;

public sealed class Yx5200Tests
{
    internal static byte[] Packet(byte command, ushort value = 0, byte feedback = 0)
    {
        byte[] bytes = [0x7e, 0xff, 6, command, feedback, (byte)(value >> 8), (byte)value, 0, 0, 0xef];
        int sum = 0;
        for (int i = 1; i <= 6; i++) sum += bytes[i];
        ushort check = unchecked((ushort)-sum);
        bytes[7] = (byte)(check >> 8); bytes[8] = (byte)check;
        return bytes;
    }
    internal static void Send(Yx5200 chip, byte[] bytes)
    {
        foreach (byte value in bytes)
        {
            chip.Write(0);
            for (int bit = 0; bit < 8; bit++) chip.Write((uint)(value >> bit & 1));
            chip.Write(1);
        }
    }
    private static byte[] State(Yx5200 chip)
    {
        return SavedState(chip).AsSpan(12, 30).ToArray();
    }

    private static byte[] SavedState(Yx5200 chip)
    {
        byte[] state = new byte[chip.ContextSize];
        Assert.Equal(state.Length, chip.SaveContext(state));
        return state;
    }

    private static byte[] ReceiveResponse(Yx5200 chip)
    {
        byte[] response = new byte[10];
        for (int i = 0; i < response.Length; i++)
        {
            Assert.False(chip.ClockTransmitBit());
            for (int bit = 0; bit < 8; bit++)
                if (chip.ClockTransmitBit()) response[i] |= (byte)(1 << bit);
            Assert.True(chip.ClockTransmitBit());
        }
        return response;
    }

    [Fact]
    public void FramesValidateHeadersAndResynchronizeAfterNoise()
    {
        using var chip = new Yx5200(new BandLimitedBuffer(1024), new Media(), CancellationToken.None);
        chip.Initialize(48000);
        chip.Reset();
        Send(chip, [0x12, 0x34, 0x56]);
        Send(chip, [0x7e, 0x7e]);
        Send(chip, Packet(6, 12)[1..]);
        Assert.Equal(12, State(chip)[14]);
        Assert.Equal(Packet(0x40, 3), ReceiveResponse(chip));
        byte[] invalid = Packet(6, 18);
        invalid[9] = 0;
        Send(chip, invalid);
        Assert.Equal(12, State(chip)[14]);
        Assert.Equal(Packet(0x40, 3), ReceiveResponse(chip));
        Send(chip, Packet(6, 14));
        Assert.Equal(14, State(chip)[14]);
    }

    [Fact]
    public void DamagedPayloadCannotSupplyAnInvalidHeaderDuringResynchronization()
    {
        using var chip = new Yx5200(new BandLimitedBuffer(1024), new Media(), CancellationToken.None);
        chip.Initialize(48000); chip.Reset();
        Send(chip, [0x7e, 0xff, 6, 3, 0x7e, 1, 6, 6, 0, 0]);
        Send(chip, [7, 0, 0, 0xef]);
        Assert.Equal(30, State(chip)[14]);
        Assert.Equal(Packet(0x40, 3), ReceiveResponse(chip));
        Send(chip, Packet(6, 15));
        Assert.Equal(15, State(chip)[14]);
    }

    [Fact]
    public void StrictChecksumRejectsCorruptionWhileCompatibleModeAcceptsShortFrames()
    {
        using var strict = new Yx5200(new BandLimitedBuffer(1024), new Media(), CancellationToken.None, requireChecksum: true);
        strict.Initialize(48000);
        strict.Reset();
        byte[] invalid = Packet(6, 15);
        invalid[8] ^= 1;
        Send(strict, invalid);
        Assert.Equal(30, State(strict)[14]);
        Assert.Equal(Packet(0x40, 4), ReceiveResponse(strict));
        Send(strict, Packet(6, 15));
        Assert.Equal(15, State(strict)[14]);
        using var compatible = new Yx5200(new BandLimitedBuffer(1024), new Media(), CancellationToken.None, requireChecksum: false);
        compatible.Initialize(48000);
        compatible.Reset();
        Send(compatible, [0x7e, 0xff, 6, 6, 0, 0, 13, 0xef]);
        Assert.Equal(13, State(compatible)[14]);
        Send(strict, invalid);
        Assert.Equal(15, State(strict)[14]);
        Assert.Equal(Packet(0x40, 4), ReceiveResponse(strict));
        Send(compatible, [0x7e, 0xff, 6, 6, 0, 0, 14, 0xef]);
        Assert.Equal(14, State(compatible)[14]);
    }

    [Fact]
    public void ResponsesAreSerializedInOrderWithEightDataBitsAndOneStop()
    {
        using var chip = new Yx5200(new BandLimitedBuffer(1024), new Media(), CancellationToken.None);
        chip.Initialize(48000);
        chip.Reset();
        Assert.Equal(9600, chip.UartBaudRate);
        Assert.True(chip.ClockTransmitBit());
        byte[] packet = Packet(6, 17, feedback: 1);
        Send(chip, packet);
        Send(chip, Packet(0x43));
        Send(chip, Packet(0x42));
        Assert.Equal(Packet(0x41), ReceiveResponse(chip));
        Assert.Equal(Packet(0x43, 17), ReceiveResponse(chip));
        Assert.Equal(Packet(0x42, 0), ReceiveResponse(chip));
        Assert.True(chip.ClockTransmitBit());
        Send(chip, Packet(0x43));
        chip.Reset();
        Assert.True(chip.ClockTransmitBit());
    }
    [Fact]
    public void ExistingCommandsRetainTheirStateAndTrackOwnership()
    {
        var media = new Media();
        using var chip = new Yx5200(new BandLimitedBuffer(1024), media, CancellationToken.None);
        chip.Initialize(48000); chip.Reset();
        Assert.Equal(30, State(chip)[14]); Assert.Equal(1, State(chip)[15]);
        Send(chip, Packet(8, 7)); Assert.Equal(7, BinaryPrimitives.ReadUInt16LittleEndian(State(chip).AsSpan(16))); Assert.Equal(1, State(chip)[13]);
        var first = media.Last!;
        Send(chip, Packet(1)); Assert.True(first.Disposed); Assert.Equal(8, State(chip)[16]);
        Send(chip, Packet(2)); Assert.Equal(7, State(chip)[16]);
        Send(chip, Packet(6, 15)); Send(chip, Packet(4)); Assert.Equal(16, State(chip)[14]);
        Send(chip, Packet(5)); Assert.Equal(15, State(chip)[14]);
        Send(chip, Packet(25)); Assert.Equal(1, State(chip)[13]);
        Send(chip, Packet(26, 1)); Assert.Equal(0, State(chip)[15]);
        Send(chip, Packet(26)); Assert.Equal(1, State(chip)[15]);
        Send(chip, Packet(14)); Assert.Equal(0, State(chip)[12]);
        Send(chip, Packet(13)); Assert.Equal(1, State(chip)[12]);
        var last = media.Last!;
        Send(chip, Packet(22)); Assert.True(last.Disposed); Assert.Equal(0, State(chip)[16]);
        Send(chip, Packet(3, 291)); Assert.Equal(0, State(chip)[13]);
        Send(chip, Packet(12)); Assert.True(media.Last!.Disposed); Assert.Equal(30, State(chip)[14]);
    }
    [Fact]
    public void NextTrackDoesNotOpenTrackThreeThousand()
    {
        var media = new Media();
        using var chip = new Yx5200(new BandLimitedBuffer(1024), media, CancellationToken.None);
        chip.Initialize(48000);
        chip.Reset();
        Send(chip, Packet(3, 2999));
        var playback = media.Last;
        Send(chip, Packet(1));
        Assert.Same(playback, media.Last);
        Assert.False(playback!.Disposed);
        Assert.Equal(2999, BinaryPrimitives.ReadUInt16LittleEndian(State(chip).AsSpan(16)));
    }

    [Fact]
    public void UartNormalizesHighLevelsAndDropsFramesWithInvalidStop()
    {
        using var chip = new Yx5200(new BandLimitedBuffer(1024), new Media(), CancellationToken.None);
        chip.Initialize(48000);
        chip.Reset();
        byte[] packet = Packet(6, 15);
        foreach (byte value in packet)
        {
            chip.Write(0);
            for (int bit = 0; bit < 8; bit++)
                chip.Write((value & (1 << bit)) != 0 ? uint.MaxValue : 0);
            chip.Write(uint.MaxValue);
        }
        Assert.Equal(15, State(chip)[14]);
        Send(chip, packet[..3]);
        chip.Write(0);
        for (int bit = 0; bit < 8; bit++) chip.Write(0);
        chip.Write(0);
        Assert.Equal(0, State(chip)[0]);
        Assert.Equal(0, State(chip)[1]);
        Send(chip, Packet(6, 12));
        Assert.Equal(12, State(chip)[14]);
    }

    [Fact]
    public void ContextPreservesTheLegacyPayloadAndLoadsThirtyByteStates()
    {
        using var chip = new Yx5200(new BandLimitedBuffer(1024), new Media(), CancellationToken.None);
        chip.Initialize(48000); chip.Reset();
        Send(chip, Packet(3, 291)); Send(chip, Packet(6, 15)); Send(chip, Packet(25, 1)); Send(chip, Packet(26, 1)); Send(chip, Packet(14));
        chip.Write(0); chip.Write(1); chip.Write(0); chip.Write(1);
        byte[] expected = new byte[30]; expected[0] = 4;
        Packet(14).CopyTo(expected, 2); expected[2] = 5;
        expected[14] = 15; BinaryPrimitives.WriteUInt16LittleEndian(expected.AsSpan(16), 291);
        byte[] actual = Enumerable.Repeat((byte)0xa5, chip.ContextSize + 4).ToArray();
        Assert.Equal(chip.ContextSize, chip.SaveContext(actual));
        Assert.Equal(expected, actual.AsSpan(12, 30).ToArray());
        Assert.All(actual[chip.ContextSize..], b => Assert.Equal(0xa5, b));
        Assert.Equal(30, chip.LoadContext(expected));
        Assert.Equal(expected, State(chip));
    }
    [Theory]
    [InlineData(1, 0)] [InlineData(1, 15)] [InlineData(1, 30)]
    [InlineData(2, 0)] [InlineData(2, 15)] [InlineData(2, 30)]
    public void SuccessiveRestoresKeepPcmAndResamplerExactlyIdentical(int channels, ushort volume)
    {
        var output = new BandLimitedBuffer(1024);
        using var original = new Yx5200(output, new Media { Channels = channels }, CancellationToken.None);
        original.Initialize(48000); original.Reset(); Send(original, Packet(8, 2)); Send(original, Packet(6, volume));
        for (int round = 0; round < 3; round++)
        {
            original.Update(256); var discarded = new short[512]; Assert.Equal(256, output.ReadSamples(discarded, 256));
            byte[] state = SavedState(original); byte[] bufferState = new byte[output.ContextSize]; output.SaveContext(bufferState);
            var restoredOutput = new BandLimitedBuffer(1024);
            using var restored = new Yx5200(restoredOutput, new Media { Channels = channels }, CancellationToken.None);
            restored.Initialize(48000); Assert.Equal(state.Length, restored.LoadContext(state)); restoredOutput.LoadContext(bufferState);
            original.Update(256); restored.Update(256);
            short[] expected = new short[512], actual = new short[512];
            Assert.Equal(256, output.ReadSamples(expected, 256)); Assert.Equal(256, restoredOutput.ReadSamples(actual, 256));
            Assert.Equal(expected, actual); Assert.Equal(SavedState(original), SavedState(restored));
            if (volume == 0) Assert.All(actual, value => Assert.Equal(0, value));
            if (channels == 1) for (int i = 0; i < actual.Length; i += 2) Assert.Equal(actual[i], actual[i + 1]);
        }
    }
    [Fact]
    public void ReadFailureUnloadsAndDisposesTheOwnedPlayback()
    {
        var media = new Media { ThrowRead = true };
        using var chip = new Yx5200(new BandLimitedBuffer(1024), media, CancellationToken.None);
        chip.Initialize(48000); chip.Reset(); Send(chip, Packet(3, 1));
        Assert.Throws<IOException>(() => chip.Update(256)); Assert.True(media.Last!.Disposed);
        Assert.Equal(0, State(chip)[12]); Assert.Equal(0, State(chip)[16]);
    }
    [Theory]
    [InlineData(0, true)] [InlineData(3, true)] [InlineData(2, false)]
    public void RejectedPlaybacksAreDisposed(int channels, bool found)
    {
        var media = new Media { Channels = channels, Found = found };
        using var chip = new Yx5200(new BandLimitedBuffer(1024), media, CancellationToken.None);
        chip.Initialize(48000); chip.Reset(); Send(chip, Packet(3, 1));
        Assert.True(media.Last!.Disposed); Assert.Equal(0, State(chip)[16]);
    }
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void LargeUpdatesAndPartialReadsKeepTheSamePcm(int channels)
    {
        var wholeOutput = new BandLimitedBuffer(4096);
        var chunkOutput = new BandLimitedBuffer(4096);
        using var whole = new Yx5200(wholeOutput, new Media { Channels = channels, MaxReadFrames = 3 }, CancellationToken.None);
        using var chunks = new Yx5200(chunkOutput, new Media { Channels = channels }, CancellationToken.None);
        whole.Initialize(48000); whole.Reset(); Send(whole, Packet(8, 1));
        chunks.Initialize(48000); chunks.Reset(); Send(chunks, Packet(8, 1));
        whole.Update(3000);
        short[] expected = new short[6000], actual = new short[6000];
        for (int count = 0; count < 3000; count += 200)
        {
            chunks.Update(200);
            Assert.Equal(200, chunkOutput.ReadSamples(expected.AsSpan(count * 2, 400), 200));
        }
        Assert.Equal(3000, wholeOutput.ReadSamples(actual, 3000));
        Assert.Equal(expected, actual);
        Assert.Equal(SavedState(chunks), SavedState(whole));
    }

    [Fact]
    public void EmptyLoopTerminatesAfterOneRestartWithoutProgress()
    {
        var media = new Media { Frames = 0 };
        using var chip = new Yx5200(new BandLimitedBuffer(1024), media, CancellationToken.None);
        chip.Initialize(48000); chip.Reset(); Send(chip, Packet(8, 1));
        chip.Update(256);
        Assert.Equal(2, media.Last!.ReadCalls);
        Assert.Equal(1, media.Last.SeekCalls);
        Assert.True(media.Last.Disposed);
        Assert.Equal(0, State(chip)[12]);
    }

    [Fact]
    public void DacHighImpedanceDoesNotStopDecoding()
    {
        var output = new BandLimitedBuffer(1024);
        var media = new Media { Frames = 1024 };
        using var chip = new Yx5200(output, media, CancellationToken.None);
        Assert.Throws<ArgumentOutOfRangeException>(() => chip.Initialize(0));
        chip.Initialize(48000); chip.Reset(); Send(chip, Packet(3, 1));
        Send(chip, Packet(26, 1));
        Assert.True(chip.DacHighImpedance);
        chip.Update(256);
        short[] pcm = new short[512];
        Assert.Equal(256, output.ReadSamples(pcm, 256));
        Assert.All(pcm, sample => Assert.Equal(0, sample));
        Assert.Equal(256ul, media.Last!.SamplePosition);
        Assert.Equal(1, State(chip)[12]);
        Send(chip, Packet(26, 0));
        Assert.False(chip.DacHighImpedance);
    }

    [Fact]
    public void PausedContextAndPendingTransmitBitsAreRestoredExactly()
    {
        var output = new BandLimitedBuffer(1024);
        using var chip = new Yx5200(output, new Media(), CancellationToken.None);
        chip.Initialize(48000); chip.Reset(); Send(chip, Packet(8, 1));
        chip.Update(32);
        Send(chip, Packet(14)); Send(chip, Packet(0x43));
        for (int bit = 0; bit < 17; bit++) chip.ClockTransmitBit();
        byte[] saved = SavedState(chip);
        using var restored = new Yx5200(new BandLimitedBuffer(1024), new Media(), CancellationToken.None);
        restored.Initialize(48000);
        Assert.Equal(saved.Length, restored.LoadContext(saved));
        Assert.Equal(saved, SavedState(restored));
        restored.Update(32);
        Assert.Equal(BinaryPrimitives.ReadUInt64LittleEndian(State(chip).AsSpan(22)),
            BinaryPrimitives.ReadUInt64LittleEndian(State(restored).AsSpan(22)));
        for (int bit = 0; bit < 100; bit++)
            Assert.Equal(chip.ClockTransmitBit(), restored.ClockTransmitBit());
        Send(restored, Packet(13));
        Assert.Equal(1, State(restored)[12]);
    }

    [Theory]
    [InlineData(0, 10)] [InlineData(1, 10)] [InlineData(14, 31)] [InlineData(13, 2)]
    public void InvalidContextsDoNotModifyTheCurrentState(int offset, byte invalid)
    {
        using var chip = new Yx5200(new BandLimitedBuffer(1024), new Media(), CancellationToken.None);
        chip.Initialize(48000); chip.Reset(); Send(chip, Packet(8, 1));
        byte[] before = SavedState(chip);
        byte[] corrupted = (byte[])before.Clone();
        corrupted[12 + offset] = invalid;
        Assert.Throws<ArgumentException>(() => chip.LoadContext(corrupted));
        Assert.Equal(before, SavedState(chip));
    }

    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)]
    [InlineData(3)] [InlineData(4)] [InlineData(5)]
    public void EveryEqualizerPresetIsRecognizedRestoredAndForwardedWithoutApproximateAudio(byte preset)
    {
        var media = new Media();
        var output = new BandLimitedBuffer(1024);
        using var chip = new Yx5200(output, media, CancellationToken.None);
        chip.Initialize(48000); chip.Reset();
        Send(chip, Packet(7, preset));
        Assert.Equal((Yx5200EqualizerPreset)preset, chip.EqualizerPreset);
        Send(chip, Packet(8, 1));
        Assert.Equal((Yx5200EqualizerPreset)preset, media.Last!.LastEqualizer);
        Assert.False(chip.EqualizerAudioApplied);
        Send(chip, Packet(0x44));
        Assert.Equal(Packet(0x44, preset), ReceiveResponse(chip));
        byte[] saved = SavedState(chip);
        var restoredMedia = new Media();
        var restoredOutput = new BandLimitedBuffer(1024);
        using var restored = new Yx5200(restoredOutput, restoredMedia, CancellationToken.None);
        restored.Initialize(48000); restored.LoadContext(saved);
        Assert.Equal((Yx5200EqualizerPreset)preset, restored.EqualizerPreset);
        Assert.Equal((Yx5200EqualizerPreset)preset, restoredMedia.Last!.LastEqualizer);
        Assert.False(restored.EqualizerAudioApplied);
        Assert.Equal(saved, SavedState(restored));
        var normalOutput = new BandLimitedBuffer(1024);
        using var reference = new Yx5200(normalOutput, new Media(), CancellationToken.None);
        reference.Initialize(48000); reference.Reset(); Send(reference, Packet(8, 1));
        chip.Update(256); reference.Update(256);
        short[] actual = new short[512], expected = new short[512];
        output.ReadSamples(actual, 256); normalOutput.ReadSamples(expected, 256);
        Assert.Equal(expected, actual);
        Send(restored, Packet(7, 6));
        Assert.Equal((Yx5200EqualizerPreset)preset, restored.EqualizerPreset);
        Assert.Equal(Packet(0x40, 5), ReceiveResponse(restored));
    }

    [Fact]
    public void CatalogQueriesAndFolderCommandsUseHostMetadata()
    {
        var media = new Media();
        using var chip = new Yx5200(new BandLimitedBuffer(1024), media, CancellationToken.None);
        chip.Initialize(48000); chip.Reset();
        Send(chip, Packet(0x48)); Assert.Equal(Packet(0x48, 6), ReceiveResponse(chip));
        Send(chip, Packet(0x47)); Assert.Equal(Packet(0x47, 0), ReceiveResponse(chip));
        Send(chip, Packet(0x46)); Assert.True(chip.ClockTransmitBit());
        Send(chip, Packet(15, 0x0207));
        Assert.Equal(new(Yx5200MediaDevice.Sd, Yx5200MediaKind.Folder, 2, 7), media.LastAddress);
        byte[] saved = SavedState(chip);
        chip.LoadContext(saved); Assert.Equal(saved, SavedState(chip));
        Send(chip, Packet(20, 0xc7cf));
        Assert.Equal(new(Yx5200MediaDevice.Sd, Yx5200MediaKind.Folder, 12, 1999), media.LastAddress);
        Send(chip, Packet(18, 3000));
        Assert.Equal(new(Yx5200MediaDevice.Sd, Yx5200MediaKind.Mp3, 0, 3000), media.LastAddress);
        saved = SavedState(chip); chip.LoadContext(saved); Assert.Equal(saved, SavedState(chip));
    }

    [Fact]
    public void AdvertisementResumeAndRestoredPcmMatchTheSuspendedTrack()
    {
        var media = new Media();
        var output = new BandLimitedBuffer(1024);
        using var chip = new Yx5200(output, media, CancellationToken.None);
        chip.Initialize(48000); chip.Reset(); Send(chip, Packet(8, 1));
        chip.Update(32); output.ReadSamples(new short[64], 32);
        var background = media.Last!;
        Send(chip, Packet(19, 2));
        Assert.Equal(Yx5200MediaKind.Advertisement, media.LastAddress.Kind);
        chip.Update(48); output.ReadSamples(new short[96], 48);
        Assert.Equal(32ul, background.SamplePosition);
        Assert.False(background.Disposed);
        byte[] saved = SavedState(chip);
        byte[] bufferState = new byte[output.ContextSize]; output.SaveContext(bufferState);
        var restoredOutput = new BandLimitedBuffer(1024);
        using var restored = new Yx5200(restoredOutput, new Media(), CancellationToken.None);
        restored.Initialize(48000); restored.LoadContext(saved); restoredOutput.LoadContext(bufferState);
        Assert.Equal(saved, SavedState(restored));
        chip.Update(256); restored.Update(256);
        short[] actual = new short[512], expected = new short[512];
        output.ReadSamples(expected, 256); restoredOutput.ReadSamples(actual, 256);
        Assert.Equal(expected, actual);
        Assert.Equal(SavedState(chip), SavedState(restored));
        Send(chip, Packet(19, 2)); Send(chip, Packet(22));
        Assert.All(media.Opened, playback => Assert.True(playback.Disposed));
    }

    [Fact]
    public void BusySleepDacAndAmplifierRemainIndependent()
    {
        var media = new Media { Frames = 1024 };
        var output = new BandLimitedBuffer(1024);
        using var chip = new Yx5200(output, media, CancellationToken.None);
        chip.Initialize(48000); chip.Reset();
        Assert.True(chip.BusyPinHigh);
        Send(chip, Packet(3, 1)); Assert.False(chip.BusyPinHigh);
        Send(chip, Packet(16, 0x011f));
        Assert.True(chip.AmplifierEnabled); Assert.Equal(31, chip.AmplifierGain);
        Send(chip, Packet(14)); Assert.True(chip.BusyPinHigh);
        Send(chip, Packet(13)); Assert.False(chip.BusyPinHigh);
        Send(chip, Packet(10)); Assert.True(chip.BusyPinHigh);
        chip.Update(32); Assert.Equal(0ul, media.Last!.SamplePosition);
        Send(chip, Packet(0x42)); Assert.Equal(Packet(0x42, 8), ReceiveResponse(chip));
        byte[] saved = SavedState(chip); chip.LoadContext(saved); Assert.Equal(saved, SavedState(chip));
        Send(chip, Packet(9, 2)); Assert.Equal(Yx5200PlaybackState.Stopped, chip.PlaybackState);
    }

    [Fact]
    public void AdKeyContactsUseTheDocumentedResistorsAndTrackMapping()
    {
        var media = new Media();
        using var chip = new Yx5200(new BandLimitedBuffer(1024), media, CancellationToken.None);
        chip.Initialize(48000);
        int[] resistances = [220000, 100000, 51000, 33000, 24000, 15000, 9100, 6200, 3000, 0];
        for (int key = 7; key <= 20; key++)
        {
            chip.Reset();
            int input = key <= 10 ? 1 : 2;
            int resistance = resistances[key <= 10 ? key - 1 : 20 - key];
            chip.SetAdKeyResistance(input, resistance, longPress: true);
            Assert.Equal((ushort)(key <= 10 ? 11 - key : key - 6), media.LastAddress.Index);
            Assert.Equal(1, State(chip)[13]);
            chip.SetAdKeyResistance(input, null);
        }
        chip.Reset();
        Send(chip, Packet(6, 15));
        chip.SetAdKeyResistance(1, 24000, longPress: true); Assert.Equal(14, State(chip)[14]);
        chip.SetAdKeyResistance(1, 15000, longPress: true); Assert.Equal(15, State(chip)[14]);
        Assert.Throws<ArgumentOutOfRangeException>(() => chip.SetAdKeyResistance(1, 12345));
    }

    [Fact]
    public void InfraredKeysPreserveNumericSelectionAndCycleAllPresets()
    {
        var media = new Media();
        using var chip = new Yx5200(new BandLimitedBuffer(1024), media, CancellationToken.None);
        chip.Initialize(48000); chip.Reset();
        chip.PressInfraredKey(Yx5200InfraredKey.Digit2);
        byte[] saved = SavedState(chip); chip.LoadContext(saved);
        chip.PressInfraredKey(Yx5200InfraredKey.Digit1);
        chip.PressInfraredKey(Yx5200InfraredKey.Confirm);
        Assert.Equal(21, media.LastAddress.Index);
        chip.PressInfraredKey(Yx5200InfraredKey.PlayPause); Assert.True(chip.BusyPinHigh);
        chip.PressInfraredKey(Yx5200InfraredKey.PlayPause); Assert.False(chip.BusyPinHigh);
        for (int preset = 1; preset <= 6; preset++)
        {
            chip.PressInfraredKey(Yx5200InfraredKey.Equalizer);
            Assert.Equal((Yx5200EqualizerPreset)(preset % 6), chip.EqualizerPreset);
        }
        chip.PressInfraredKey(Yx5200InfraredKey.Sleep);
        Assert.Equal(Yx5200PlaybackState.Sleeping, chip.PlaybackState);
        chip.PressInfraredKey(Yx5200InfraredKey.CycleDevice);
        Assert.Equal(Yx5200PlaybackState.Stopped, chip.PlaybackState);
    }

    [Theory]
    [InlineData(17, 1)] [InlineData(23, 2)] [InlineData(24, 0)]
    public void PlaybackModesAndRateChangesRestoreTheSamePcm(byte command, ushort parameter)
    {
        var output = new BandLimitedBuffer(2048);
        using var chip = new Yx5200(output, new Media { DifferentRates = true }, CancellationToken.None);
        chip.Initialize(48000); chip.Reset(); Send(chip, Packet(command, parameter));
        byte[] saved = SavedState(chip);
        byte[] bufferState = new byte[output.ContextSize]; output.SaveContext(bufferState);
        var restoredOutput = new BandLimitedBuffer(2048);
        using var restored = new Yx5200(restoredOutput, new Media { DifferentRates = true }, CancellationToken.None);
        restored.Initialize(48000); restored.LoadContext(saved); restoredOutput.LoadContext(bufferState);
        chip.Update(600);
        short[] actual = new short[1200], expected = new short[1200];
        output.ReadSamples(expected, 600);
        for (int count = 0; count < 600; count += 100)
        {
            restored.Update(100);
            restoredOutput.ReadSamples(actual.AsSpan(count * 2, 200), 100);
        }
        Assert.Equal(expected, actual);
        Assert.Equal(SavedState(chip), SavedState(restored));
    }

    [Fact]
    public void EndOfTrackSilenceOccursAtTheExactInputClock()
    {
        var output = new BandLimitedBuffer(1024);
        var reference = new BandLimitedBuffer(1024);
        reference.SetRates(48000, 48000);
        using var chip = new Yx5200(output, new Media(), CancellationToken.None);
        chip.Initialize(48000); chip.Reset(); Send(chip, Packet(3, 1));
        int previous = 0;
        for (uint frame = 0; frame < 128; frame++)
        {
            int value = (int)(frame * 157 % 20000) - 10000;
            reference.AddDeltaFast(frame, value - previous, previous - value);
            previous = value;
        }
        reference.AddDeltaFast(128, -previous, previous);
        reference.EndFrame(256);
        chip.Update(256);
        short[] actual = new short[512], expected = new short[512];
        output.ReadSamples(actual, 256); reference.ReadSamples(expected, 256);
        Assert.Equal(expected, actual);
        Assert.Equal(Yx5200PlaybackState.Stopped, chip.PlaybackState);
        Assert.Equal(Packet(0x3d, 1), ReceiveResponse(chip));
    }

    [Fact]
    public void MissingAdvertisementKeepsTheOriginalDecoderAndPosition()
    {
        var media = new Media();
        using var chip = new Yx5200(new BandLimitedBuffer(1024), media, CancellationToken.None);
        chip.Initialize(48000); chip.Reset(); Send(chip, Packet(8, 1));
        chip.Update(32);
        var original = media.Last!;
        media.Found = false;
        Send(chip, Packet(19, 2));
        Assert.False(original.Disposed);
        Assert.Equal(32ul, original.SamplePosition);
        Assert.True(media.Last!.Disposed);
        Assert.Equal(Yx5200PlaybackState.Playing, chip.PlaybackState);
        Assert.Equal(Packet(0x40, 6), ReceiveResponse(chip));
    }

    [Fact]
    public void RemainingInfraredControlsReuseTheSameChipCommands()
    {
        var media = new Media();
        using var chip = new Yx5200(new BandLimitedBuffer(1024), media, CancellationToken.None);
        chip.Initialize(48000); chip.Reset(); Send(chip, Packet(3, 7));
        chip.PressInfraredKey(Yx5200InfraredKey.Next); Assert.Equal(8, media.LastAddress.Index);
        chip.PressInfraredKey(Yx5200InfraredKey.Previous); Assert.Equal(7, media.LastAddress.Index);
        Send(chip, Packet(6, 15));
        chip.PressInfraredKey(Yx5200InfraredKey.Previous, true); Assert.Equal(14, State(chip)[14]);
        chip.PressInfraredKey(Yx5200InfraredKey.Next, true); Assert.Equal(15, State(chip)[14]);
        chip.PressInfraredKey(Yx5200InfraredKey.VolumeDown); Assert.Equal(14, State(chip)[14]);
        chip.PressInfraredKey(Yx5200InfraredKey.VolumeUp); Assert.Equal(15, State(chip)[14]);
        chip.PressInfraredKey(Yx5200InfraredKey.ToggleInterruptMode);
        chip.PressInfraredKey(Yx5200InfraredKey.Digit1); chip.PressInfraredKey(Yx5200InfraredKey.Confirm);
        Assert.Equal(7, media.LastAddress.Index);
        chip.PressInfraredKey(Yx5200InfraredKey.ToggleInterruptMode);
        chip.PressInfraredKey(Yx5200InfraredKey.Digit1); chip.PressInfraredKey(Yx5200InfraredKey.Confirm);
        Assert.Equal(1, media.LastAddress.Index);
        chip.PressInfraredKey(Yx5200InfraredKey.RepeatAll);
        Assert.Equal(1, media.LastAddress.Index);
    }

    [Fact]
    public void LongFramesAlwaysValidateChecksumAndDoNotEndAtChecksumEf()
    {
        using var chip = new Yx5200(new BandLimitedBuffer(1024), new Media(), CancellationToken.None);
        chip.Initialize(48000); chip.Reset();
        byte[] invalid = Packet(6, 15);
        invalid[8] ^= 1;
        Send(chip, invalid);
        Assert.Equal(30, State(chip)[14]);
        Assert.Equal(Packet(0x40, 4), ReceiveResponse(chip));
        invalid = Packet(6, 13);
        invalid[7] = 0xef;
        Send(chip, invalid[..8]);
        Assert.Equal(30, State(chip)[14]);
        Assert.True(chip.ClockTransmitBit());
        Send(chip, invalid[8..]);
        Assert.Equal(30, State(chip)[14]);
        Assert.Equal(Packet(0x40, 4), ReceiveResponse(chip));
    }

    [Fact]
    public void ShortReceiverRejectsAContextWhosePartialFrameExceedsItsFormat()
    {
        using var longReceiver = new Yx5200(new BandLimitedBuffer(1024), new Media(), CancellationToken.None);
        longReceiver.Initialize(48000); longReceiver.Reset();
        Send(longReceiver, Packet(6, 15)[..8]);
        byte[] partial = SavedState(longReceiver);
        using var shortReceiver = new Yx5200(new BandLimitedBuffer(1024), new Media(), CancellationToken.None, requireChecksum: false);
        shortReceiver.Initialize(48000); shortReceiver.Reset();
        byte[] before = SavedState(shortReceiver);
        Assert.Throws<ArgumentException>(() => shortReceiver.LoadContext(partial));
        Assert.Equal(before, SavedState(shortReceiver));
    }

    [Fact]
    public void UnconnectedTransmitDoesNotAccumulateResponses()
    {
        using var chip = new Yx5200(new BandLimitedBuffer(1024), new Media(), CancellationToken.None, transmitConnected: false);
        chip.Initialize(48000); chip.Reset();
        int size = chip.ContextSize;
        for (int i = 0; i < 10000; i++) Send(chip, Packet(0x43));
        Assert.Equal(size, chip.ContextSize);
        Assert.False(chip.HostTransmitOverflowed);
        for (int bit = 0; bit < 100; bit++) Assert.True(chip.ClockTransmitBit());
    }

    [Fact]
    public void HostTransmitBudgetIsExplicitAndBounded()
    {
        using var chip = new Yx5200(new BandLimitedBuffer(1024), new Media(), CancellationToken.None, transmitBufferLimit: 20);
        chip.Initialize(48000); chip.Reset();
        int size = chip.ContextSize;
        for (int i = 0; i < 10000; i++) Send(chip, Packet(0x43));
        Assert.Equal(size + 20, chip.ContextSize);
        Assert.True(chip.HostTransmitOverflowed);
        Assert.Equal(Packet(0x43, 30), ReceiveResponse(chip));
        Assert.Equal(Packet(0x43, 30), ReceiveResponse(chip));
        Assert.Equal(size, chip.ContextSize);
        chip.Reset(); Assert.False(chip.HostTransmitOverflowed);
    }

    [Fact]
    public void TransmitAdvancesWhenTheHostDoesNotObserveItsBits()
    {
        using var chip = new Yx5200(new BandLimitedBuffer(1024), new Media(), CancellationToken.None);
        chip.Initialize(48000); chip.Reset();
        int size = chip.ContextSize;
        for (int i = 0; i < 100; i++)
        {
            Send(chip, Packet(0x43));
            for (int bit = 0; bit < 100; bit++) _ = chip.ClockTransmitBit();
            Assert.Equal(size, chip.ContextSize);
        }
        Assert.False(chip.HostTransmitOverflowed);
    }

    [Theory]
    [InlineData(17, 1)] [InlineData(24, 0)]
    public void DecoderFailureAfterAnAdvancedPositionCannotLoopWithoutPcm(byte command, ushort parameter)
    {
        var media = new Media { FailWithoutProgress = true };
        var output = new BandLimitedBuffer(1024);
        using var chip = new Yx5200(output, media, CancellationToken.None);
        chip.Initialize(48000); chip.Reset(); Send(chip, Packet(command, parameter));
        chip.Update(32);
        Assert.Equal(Yx5200PlaybackState.Stopped, chip.PlaybackState);
        Assert.True(media.Opened.Count <= media.GetTracks(Yx5200MediaDevice.Sd, Yx5200MediaKind.Index, 0).Count + 1);
        Assert.All(media.Opened, track => Assert.True(track.Disposed));
        short[] pcm = new short[64]; output.ReadSamples(pcm, 32);
        Assert.All(pcm, value => Assert.Equal(0, value));
    }

    internal sealed class Media : IYx5200MediaProvider
    {
        internal int Channels = 2;
        internal bool ThrowRead;
        internal bool Found = true;
        internal int Frames = 128;
        internal int MaxReadFrames = int.MaxValue;
        internal bool DifferentRates;
        internal bool FailWithoutProgress;
        internal Playback? Last;
        internal Yx5200MediaAddress LastAddress;
        internal readonly List<Playback> Opened = new();
        public IReadOnlyList<Yx5200MediaDevice> AvailableDevices => [Yx5200MediaDevice.Sd];
        public ushort? FirmwareVersion => null;
        public IReadOnlyList<ushort> GetTracks(Yx5200MediaDevice device, Yx5200MediaKind kind, ushort folder)
            => device == Yx5200MediaDevice.Sd ? [1, 2, 7, 8, 291, 2999] : [];
        public bool OpenTrack(Yx5200MediaAddress address, CancellationToken cancellation, out IYx5200AudioPlayback? playback)
        {
            cancellation.ThrowIfCancellationRequested();
            LastAddress = address;
            Last = new Playback(Channels, ThrowRead, Frames, MaxReadFrames,
                DifferentRates && address.Index == 2 ? 24000 : 48000, FailWithoutProgress);
            Opened.Add(Last);
            playback = Last;
            return Found;
        }
    }
    internal sealed class Playback(int channels, bool throwRead, int totalFrames, int maxReadFrames, int sampleRate, bool failWithoutProgress) : IYx5200AudioPlayback
    {
        public int Channels => channels;
        public int SampleRate => sampleRate;
        public ulong SamplePosition { get; private set; } = failWithoutProgress ? 1ul : 0ul;
        public bool HasError => failWithoutProgress;
        internal bool Disposed;
        internal int ReadCalls;
        internal int SeekCalls;
        internal Yx5200EqualizerPreset? LastEqualizer;
        public bool TrySetEqualizer(Yx5200EqualizerPreset preset) { LastEqualizer = preset; return false; }
        public int ReadSamples(Span<short> destination)
        {
            if (throwRead) throw new IOException("Playback failure");
            ReadCalls++;
            if (failWithoutProgress) return 0;
            int frames = Math.Min(Math.Min(destination.Length / Channels, maxReadFrames), totalFrames - (int)SamplePosition);
            for (int i = 0; i < frames; i++)
            {
                short value = (short)(((SamplePosition + (ulong)i) * 157 % 20000) - 10000);
                destination[i * Channels] = value;
                if (Channels == 2) destination[i * Channels + 1] = (short)-value;
            }
            SamplePosition += (ulong)frames; return frames * Channels;
        }
        public void SeekSample(ulong position) { SeekCalls++; SamplePosition = position; }
        public void Dispose() => Disposed = true;
    }
}
