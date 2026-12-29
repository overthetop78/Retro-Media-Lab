using System.Buffers.Binary;
using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Contracts;
using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Enums;
using MitsubishiFamily = RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Services.M5881x;

namespace RetroMediaLab.Chips.Tests.Custom.Mitsubishi.M5881x;

public sealed class M5881xTests
{
    [Theory]
    [InlineData(M5881xVariant.M58815P, M5881xGame.Volleyball, false)]
    [InlineData(M5881xVariant.M58815P, M5881xGame.Volleyball, true)]
    [InlineData(M5881xVariant.M58815P, M5881xGame.Tennis, false)]
    [InlineData(M5881xVariant.M58815P, M5881xGame.Tennis, true)]
    [InlineData(M5881xVariant.M58815P, M5881xGame.Hockey, false)]
    [InlineData(M5881xVariant.M58815P, M5881xGame.Hockey, true)]
    [InlineData(M5881xVariant.M58816P, M5881xGame.Volleyball, false)]
    [InlineData(M5881xVariant.M58816P, M5881xGame.Volleyball, true)]
    [InlineData(M5881xVariant.M58816P, M5881xGame.Tennis, false)]
    [InlineData(M5881xVariant.M58816P, M5881xGame.Tennis, true)]
    [InlineData(M5881xVariant.M58816P, M5881xGame.Hockey, false)]
    [InlineData(M5881xVariant.M58816P, M5881xGame.Hockey, true)]
    public void SixGameVariantsAdvanceReproduciblyWithOpaqueVideoAndSound(M5881xVariant variant, M5881xGame game, bool doubles)
    {
        var first = new MitsubishiFamily(variant, 17);
        var second = new MitsubishiFamily(variant, 17);
        var input = new M5881xInput(new(game, doubles, false, false, false), true, 0, 0, 32768, 32768);
        first.SetInput(input);
        second.SetInput(input);
        first.RunFrame();
        second.RunFrame();
        var before = first.Video.ToArray();
        input = input with { ResetPressed = false };
        first.SetInput(input);
        second.SetInput(input);
        var sound = false;
        for (var frame = 0; frame < 600; frame++)
        {
            first.RunFrame();
            second.RunFrame();
            Assert.True(first.Video.Span.SequenceEqual(second.Video.Span));
            Assert.True(first.Audio.Span.SequenceEqual(second.Audio.Span));
            sound |= first.Audio.Span.ContainsAnyExcept((short)0);
        }
        Assert.False(before.AsSpan().SequenceEqual(first.Video.Span));
        Assert.True(sound);
        Assert.Equal(320 * 240 * 4, first.Video.Length);
        Assert.Equal(first.SampleRate / first.FramesPerSecond, first.Audio.Length);
        for (var offset = 3; offset < first.Video.Length; offset += 4)
            Assert.Equal(byte.MaxValue, first.Video.Span[offset]);
    }

    [Fact]
    public void PotentiometerSetsAnAbsoluteBoundedPositionAndIgnoresDirectionalContacts()
    {
        var chip = new MitsubishiFamily(M5881xVariant.M58816P, 17);
        var input = new M5881xInput(new(M5881xGame.Tennis, false, false, false, false), false, 1, -1, 0, 65535);
        chip.SetInput(input);
        chip.RunFrame();
        Assert.Equal(65 / 4, FindPaddleTop(chip, 190 / 4));
        Assert.Equal(745 / 4, FindPaddleTop(chip, 1060 / 4));
        input = input with { LeftPosition = 65535, RightPosition = 0, LeftDirection = -1, RightDirection = 1 };
        chip.SetInput(input);
        chip.RunFrame();
        Assert.Equal(745 / 4, FindPaddleTop(chip, 190 / 4));
        Assert.Equal(65 / 4, FindPaddleTop(chip, 1060 / 4));
    }

    [Fact]
    public void DirectionalControlsWrapAndIgnorePotentiometerPositions()
    {
        var chip = new MitsubishiFamily(M5881xVariant.M58815P, 17);
        chip.SetInput(new(new(M5881xGame.Tennis, false, false, false, false), false, 1, 0, 65535, 0));
        for (var frame = 0; frame < 100; frame++) chip.RunFrame();
        // Départ à 405, 100 déplacements de 11, période de 940, origine -65.
        Assert.Equal(565 / 4, FindPaddleTop(chip, 190 / 4));
        Assert.Equal(405 / 4, FindPaddleTop(chip, 1060 / 4));
    }

    [Theory]
    [InlineData(M5881xVariant.M58815P)]
    [InlineData(M5881xVariant.M58816P)]
    public void InstancesKeepIndependentStateAndReuseTheirBuffersWithoutFrameAllocations(M5881xVariant variant)
    {
        var first = new MitsubishiFamily(variant, 17);
        var second = new MitsubishiFamily(variant, 17);
        second.RunFrame();
        var untouched = second.Video.ToArray();
        first.SetInput(new(new(M5881xGame.Tennis, true, true, false, true), true, 1, -1, 0, 0));
        for (var frame = 0; frame < 10; frame++) first.RunFrame();
        first.SetInput(new(new(M5881xGame.Tennis, true, true, false, true), false, 1, -1, 0, 0));
        for (var frame = 0; frame < 200; frame++) first.RunFrame();
        var video = first.Video;
        var audio = first.Audio;
        var start = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 100; frame++) first.RunFrame();
        Assert.Equal(start, GC.GetAllocatedBytesForCurrentThread());
        Assert.True(video.Equals(first.Video));
        Assert.True(audio.Equals(first.Audio));
        Assert.True(untouched.AsSpan().SequenceEqual(second.Video.Span));
    }

    [Fact]
    public void OnlyTheFamilyApiAndItsContractsAreExported()
    {
        var types = typeof(MitsubishiFamily).Assembly.GetExportedTypes()
            .Where(type => type.Namespace?.StartsWith("RetroMediaLab.Chips.Custom.Mitsubishi.M5881x", StringComparison.Ordinal) == true);
        Assert.All(types, type => Assert.Contains(".Common.", type.Namespace!));
        Assert.DoesNotContain(types, type => type.Name is "M58815PModel" or "M58816PModel");
        Assert.Throws<ArgumentOutOfRangeException>(() => new MitsubishiFamily((M5881xVariant)99, 17));
    }

    private static int FindPaddleTop(MitsubishiFamily chip, int x)
    {
        for (var y = 0; y < chip.Height; y++)
            if (BinaryPrimitives.ReadUInt32LittleEndian(chip.Video.Span.Slice((y * chip.Width + x) * 4, 4)) == 0xffd0ecb2)
                return y;
        return -1;
    }
}
