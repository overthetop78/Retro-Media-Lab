using System.Reflection;
using RetroMediaLab.Chips.Controllers.Hitachi.YGR;

namespace RetroMediaLab.Chips.Tests.Controllers.Hitachi.YGR;
public sealed class YgrFifoTests
{
    [Fact]
    public void OverflowDoesNotReplaceTheQueuedWords()
    {
        Ygr chip = new(_ => 0, (_, _) =>
        {
        }, () => 0, (_, _) =>
        {
        });
        var write = typeof(Ygr).GetMethod("WriteFifo", BindingFlags.Instance | BindingFlags.NonPublic)!.CreateDelegate<Action<ushort>>(chip);
        var read = typeof(Ygr).GetMethod("ReadFifo", BindingFlags.Instance | BindingFlags.NonPublic)!.CreateDelegate<Func<ushort>>(chip);
        var count = typeof(Ygr).GetField("_fifoCount", BindingFlags.Instance | BindingFlags.NonPublic)!;
        int capacity = ((ushort[])typeof(Ygr).GetField("_fifo", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(chip)!).Length;
        for (int i = 0; i < capacity; i++)
            write((ushort)i);
        write(0xFFFF);
        Assert.Equal(capacity, count.GetValue(chip));
        for (int i = 0; i < capacity; i++)
            Assert.Equal((ushort)i, read());
        Assert.Equal(0, count.GetValue(chip));
        write(0xABCD);
        Assert.Equal(0xABCD, read());
    }

    [Fact]
    public void RequestAndWaitMatchValidStateTruthTables()
    {
        Ygr chip = new(_ => 0, (_, _) =>
        {
        }, () => 0, (_, _) =>
        {
        });
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var control = typeof(Ygr).GetField("_transferControl", flags)!;
        var counter = typeof(Ygr).GetField("_fifoCount", flags)!;
        int capacity = ((ushort[])typeof(Ygr).GetField("_fifo", flags)!.GetValue(chip)!).Length;
        for (ushort value = 0; value < 8; value++)
            foreach (int count in new[]
            {
                0,
                1,
                2,
                capacity - 1,
                capacity
            }

            )
            {
                control.SetValue(chip, value);
                counter.SetValue(chip, count);
                Assert.Equal((value & 4) != 0 && count < capacity && ((value & 1) == 0 || count > 0), chip.DreqAsserted());
                foreach (int size in new[]
                {
                    1,
                    2,
                    4
                }

                )
                {
                    bool expected = (value & 4) != 0 && (size == 1 ? count == 0 : size == 2 ? count < 2 : true);
                    Assert.Equal(expected, chip.CheckABusWait(0x05800000, size));
                    Assert.False(chip.CheckABusWait(0x05801000, size));
                }
            }
    }
}
