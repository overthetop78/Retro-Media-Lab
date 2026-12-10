using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Enums;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;
using static RetroMediaLab.Chips.Tests.Shared.Upd765TestCommands;

namespace RetroMediaLab.Chips.Tests.Controllers.NEC.FDC.UPD765;

public sealed class BusTests
{
    [Theory]
    [InlineData("_delay")] [InlineData("_powerDelay")] [InlineData("_indexSkipClocks")]
    [InlineData("_syncGapCells")] [InlineData("_writeGapCells")] [InlineData("_hostOffset")]
    [InlineData("_offset")] [InlineData("_crcOffset")] [InlineData("_writeCount")]
    public void NegativeContextCountersAreRejectedWithoutMutation(string name)
    {
        var chip = Device();
        try
        {
            var field = typeof(Upd765).GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            object original = field.GetValue(chip)!;
            field.SetValue(chip, field.FieldType == typeof(long) ? (object)(-1L) : -1);
            var corrupt = chip.SaveContext();
            field.SetValue(chip, original);
            var expected = chip.SaveContext();
            Assert.False(chip.CanLoadContext(corrupt));
            Assert.Throws<System.IO.InvalidDataException>(() => chip.LoadContext(corrupt));
            Assert.Equal(expected, chip.SaveContext());
        }
        finally { chip.Reset(); }
    }

    [Fact]
    public void SpanContextUsesTheProvidedBufferAndPreservesTheFormat()
    {
        var chip = Device();
        try
        {
            var expected = chip.SaveContext();
            var destination = new byte[chip.ContextSize + 1];
            destination[^1] = 0xa5;
            chip.SaveContext(destination);
            Assert.Equal(expected, destination[..^1]);
            Assert.Equal(0xa5, destination[^1]);
            var small = new byte[chip.ContextSize - 1];
            Assert.Throws<ArgumentException>(() => chip.SaveContext(small));
            Assert.All(small, value => Assert.Equal(0, value));

        }
        finally { chip.Reset(); }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void ResetAndReleaseInsideBusCallbackCannotEraseANewRead(bool acknowledge)
    {
        var chip = Device();
        bool reset = false;
        try
        {
            Set(chip, "_request", true);
            Set(chip, "_dmaSuppressed", !acknowledge);
            chip.DataRequestChanged = _ =>
            {
                if (reset) return;
                reset = true;
                chip.SetReset(true);
                chip.SetReset(false);
                chip.SetBus(true, true, false, false);
            };
            chip.SetBus(true, false, false, true, dmaAcknowledge: acknowledge);
            Assert.True(reset);
            Assert.NotNull(chip.BusData);
            Assert.True(Get<bool>(chip, "_busReading"));
            Assert.False(Get<bool>(chip, "_dmaAcknowledged"));
        }
        finally { chip.DataRequestChanged = null; chip.Reset(); }
    }

    [Theory]
    [InlineData(false, false)] [InlineData(false, true)]
    [InlineData(true, false)] [InlineData(true, true)]
    public void BusTransferCompletionCannotClearANewReadAfterReset(bool writing, bool dma)
    {
        var chip = Device(); bool reset = false;
        try
        {
            Specify(chip, !dma);
            Set(chip, "_phase", writing ? Upd765Phase.Writing : Upd765Phase.Reading);
            Set(chip, "_request", true);
            chip.SetBus(true, !writing, writing, true, dmaAcknowledge: dma, value: 0xa5);
            // A pending PIO transfer has already published its IRQ.
            if (!dma) Set(chip, "_irq", true);
            // Publish the completion through the appropriate IRQ/DRQ callback.
            Set(chip, "_dmaSuppressed", false);
            chip.DataRequestChanged = _ => Restart();
            chip.InterruptChanged = _ => Restart();
            chip.SetBus(true, false, false, true, dmaAcknowledge: dma);
            Assert.True(reset);
            Assert.True(Get<bool>(chip, "_busReading"));
            Assert.Equal(Upd765BusAccess.Status, Get<Upd765BusAccess>(chip, "_busReadAccess"));
            void Restart()
            {
                if (reset) return;
                reset = true;
                chip.SetReset(true); chip.SetReset(false);
                chip.SetBus(true, true, false, false);
            }
        }
        finally { chip.DataRequestChanged = null; chip.InterruptChanged = null; chip.Reset(); }
    }

    [Theory]
    [InlineData((int)Upd765SerialPhase.Id, "_idOffset", 6)]
    [InlineData((int)Upd765SerialPhase.Crc, "_crcOffset", 2)]
    [InlineData((int)Upd765SerialPhase.Format, "_offset", 5)]
    public void InvalidPhaseOffsetsAreRejectedWithoutMutation(int phase, string field, int value)
    {
        var chip = Device();
        try
        {
            var expected = chip.SaveContext();
            Set(chip, "_serialPhase", (Upd765SerialPhase)phase); Set(chip, field, value);
            var corrupt = chip.SaveContext(); chip.LoadContext(expected);
            Assert.False(chip.CanLoadContext(corrupt));
            Assert.Throws<System.IO.InvalidDataException>(() => chip.LoadContext(corrupt));
            Assert.Equal(expected, chip.SaveContext());
        }
        finally { chip.Reset(); }
    }

    [Fact]
    public void AuxiliarySoftwareResetKeepsTheNewBusOpenedByItsCallback()
    {
        var chip = Device(Upd765Model.Upd72065B);
        bool restarted = false;
        try
        {
            Get<Upd765DriveControl>(chip, "_drives").SenseDriveStatus(0);
            chip.SetBus(true, false, true, false, value: (byte)Upd765AuxiliaryCommand.SoftwareReset);
            chip.DriveSignalsChanged = () =>
            {
                if (restarted) return;
                restarted = true;
                chip.SetBus(true, true, false, false);
            };
            chip.SetBus(true, false, false, false);
            Assert.True(restarted);
            Assert.True(Get<bool>(chip, "_busReading"));
            Assert.Equal(Upd765BusAccess.Status, Get<Upd765BusAccess>(chip, "_busReadAccess"));
        }
        finally { chip.DriveSignalsChanged = null; chip.Reset(); }
    }

    private delegate void ResultCall(Upd765 chip, ReadOnlySpan<byte> result, bool interrupt);

    [Fact]
    public void ResultDoesNotBypassTheSetRequestGenerationGuard()
    {
        var chip=Device();Set(chip,"_request",true);bool reset=false;int late=0;
        chip.DataRequestChanged=_=>{if(reset)return;reset=true;chip.SetReset(true);chip.SetReset(false);Set(chip,"_resultInterrupt",true);};
        chip.InterruptChanged=_=>{if(reset)late++;};
        try
        {
            var call=typeof(Upd765).GetMethod("Result",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!.CreateDelegate<ResultCall>();
            call(chip,new byte[]{0x80},true);Assert.True(reset);Assert.Equal(0,late);Assert.False(chip.Irq);Assert.True(Get<bool>(chip,"_resultInterrupt"));
        }
        finally {chip.DataRequestChanged=null;chip.InterruptChanged=null;chip.Reset();}
    }

    [Fact]
    public void ContextPreservesAHeldReadStrobeAndAcknowledgesOnlyItsRelease()
    {
        var chip=Device();Specify(chip,true);Set(chip,"_phase",Upd765Phase.Reading);Set(chip,"_request",true);Set(chip,"_dataLatch",(byte)0xa5);
        try
        {
            chip.SetBus(true,true,false,true);Assert.Equal((byte?)0xa5,chip.BusData);var saved=chip.SaveContext();
            chip.SetBus(true,false,false,true);Assert.Equal(1,Get<int>(chip,"_hostOffset"));
            chip.LoadContext(saved);Assert.Equal((byte?)0xa5,chip.BusData);Assert.Equal(0,Get<int>(chip,"_hostOffset"));
            chip.SetBus(true,false,false,true);Assert.Equal(1,Get<int>(chip,"_hostOffset"));Assert.Equal(1,chip.ReadBytes(0));
        }
        finally {chip.Reset();}
    }

    [Fact]
    public void InvalidContextNeverMutatesTheControllerOrNotifiesItsOwner()
    {
        var chip=Device();Send(chip,0xff);var saved=chip.SaveContext();int callbacks=0;chip.InterruptChanged=_=>callbacks++;chip.DataRequestChanged=_=>callbacks++;chip.DriveSignalsChanged=()=>callbacks++;
        try
        {
            for(int length=0;length<saved.Length;length++)
            {
                Assert.False(chip.CanLoadContext(saved.AsSpan(0,length)));
                Assert.ThrowsAny<System.IO.IOException>(()=>chip.LoadContext(saved.AsSpan(0,length)));
                Assert.Equal(saved,chip.SaveContext());
            }
            var corrupted=(byte[])saved.Clone();corrupted[0]^=0xff;Assert.False(chip.CanLoadContext(corrupted));
            Assert.Throws<System.IO.InvalidDataException>(()=>chip.LoadContext(corrupted));
            Assert.False(chip.CanLoadContext(saved.Concat(new byte[]{0}).ToArray()));
            var incompatible=RetroMediaLab.Chips.Tests.Shared.Upd765TestCommands.Create(_=>0x38,(_,_)=>{},clockFrequency:2_000_000);
            try{Assert.False(incompatible.CanLoadContext(saved));}finally{incompatible.Reset();}
            Assert.Equal(0,callbacks);Assert.Equal(saved,chip.SaveContext());
        }
        finally {chip.InterruptChanged=null;chip.DataRequestChanged=null;chip.DriveSignalsChanged=null;chip.Reset();}
    }

    [Fact]
    public void LoadingDuringAnOutputCallbackCancelsTheOldChannelContinuation()
    {
        var chip=Device();var saved=chip.SaveContext();var w=Get<Upd765WriteChannel>(chip,"_writer");bool restored=false;
        chip.WriteEnableChanged=(_,high)=>{if(!high||restored)return;restored=true;chip.LoadContext(saved);};
        try
        {
            w.TryQueue(0xff);w.SetGate(true);w.SetClock(true);chip.Advance(16);
            Assert.True(restored);Assert.Equal(saved,chip.SaveContext());Assert.False(chip.WriteData);Assert.False(chip.WriteEnable);
        }
        finally {chip.WriteEnableChanged=null;chip.Reset();}
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void SetRequestResetCallbackCannotPublishAnInterruptFromTheNextGeneration(bool request)
    {
        var chip = Device();
        Set(chip, "_request", !request);
        bool callbackReturned = false, reset = false;
        int lateInterrupts = 0;
        chip.InterruptChanged = _ => { if (callbackReturned) lateInterrupts++; };
        chip.DataRequestChanged = _ =>
        {
            if (reset) return;
            reset = true;
            chip.SetReset(true);
            chip.SetReset(false);
            // Stage a pending cause owned by the new generation, before its publication.
            Set(chip, "_resultInterrupt", true);
            callbackReturned = true;
        };
        try
        {
            typeof(Upd765).GetMethod("SetRequest", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(chip, new object[] { request });
            Assert.True(reset); Assert.Equal(0, lateInterrupts); Assert.False(chip.Irq);
            Assert.True(Get<bool>(chip, "_resultInterrupt"));
            // The new generation can still publish its own pending cause normally.
            typeof(Upd765).GetMethod("UpdateInterrupt", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(chip, null);
            Assert.True(chip.Irq); Assert.Equal(1, lateInterrupts);
        }
        finally { chip.DataRequestChanged = null; chip.InterruptChanged = null; chip.Reset(); }
    }

    [Theory]
    [InlineData(false, false)] [InlineData(true, false)]
    [InlineData(false, true)] [InlineData(true, true)]
    public void DmaResetCallbackCannotConsumeAByteFromTheNewGeneration(bool writing, bool restart)
    {
        var chip = Device();
        Set(chip, "_phase", writing ? Upd765Phase.Writing : Upd765Phase.Reading);
        Set(chip, "_request", true); Set(chip, "_dataLatch", (byte)0xa5);
        bool reset = false;
        chip.DataRequestChanged = high =>
        {
            if (high || reset) return;
            reset = true; chip.SetReset(true);
            if (restart)
            {
                chip.SetReset(false);
                Set(chip, "_phase", writing ? Upd765Phase.Writing : Upd765Phase.Reading);
                Set(chip, "_request", true); Set(chip, "_dataLatch", (byte)0x5a);
            }
        };
        try
        {
            if (writing) chip.WriteDma(0x33); else Assert.Equal(0xff, chip.ReadDma());
            Assert.True(reset); Assert.Equal(0, Get<int>(chip, "_hostOffset"));
            Assert.Equal(restart, Get<bool>(chip, "_request"));
            Assert.False(Get<bool>(chip, "_hostDataReady"));
        }
        finally { chip.DataRequestChanged = null; chip.Reset(); }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void TransferNotificationSeesTerminalCountBeforeReset(bool writing)
    {
        var chip = Device(); Specify(chip, true);
        Set(chip, "_phase", writing ? Upd765Phase.Writing : Upd765Phase.Reading);
        Set(chip, "_request", true); Set(chip, "_dataLatch", (byte)0xa5);
        chip.SetTerminalCount(true);
        bool observed = false;
        chip.InterruptChanged = high =>
        {
            if (high || observed) return;
            observed = true;
            Assert.True(Get<bool>(chip, "_terminalCount"));
            Assert.Equal(1, Get<int>(chip, "_hostOffset"));
            chip.SetReset(true);
        };
        Set(chip, "_irq", true);
        try
        {
            if (writing) chip.WriteFifo(0x33); else Assert.Equal(0xa5, chip.ReadFifo());
            Assert.True(observed); Assert.False(Get<bool>(chip, "_terminalCount"));
            Assert.Equal(0, Get<int>(chip, "_hostOffset"));
        }
        finally { chip.InterruptChanged = null; chip.Reset(); }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void ResetDuringWriteClockCannotReopenTheOldGate(bool restart)
    {
        var chip = Device();
        var writer = Get<Upd765WriteChannel>(chip, "_writer");
        Set(chip, "_writeGapCells", 1); writer.SetGate(true);
        bool reset = false;
        Action callback = () =>
        {
            reset = true; chip.SetReset(true);
            if (restart) { chip.SetReset(false); chip.WriteFifo(0x10); }
        };
        writer.WordRequested += callback;
        try
        {
            chip.SetWriteClock(true);
            Assert.True(reset); Assert.False(writer.Gate); Assert.False(chip.WriteEnable);
            chip.SetWriteClock(false); Assert.False(writer.Gate);
        }
        finally { writer.WordRequested -= callback; chip.Reset(); }
    }

    private static void Set<T>(object instance, string name, T value) => (instance is Upd765 ? typeof(Upd765) : instance.GetType())
        .GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.SetValue(instance, value);
    private static T Get<T>(object instance, string name) => (T)(instance is Upd765 ? typeof(Upd765) : instance.GetType())
        .GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(instance)!;

    [Theory]
    [InlineData(Upd765Model.Upd765A, 0x80)]
    [InlineData(Upd765Model.Upd765B, 0x90)]
    [InlineData(Upd765Model.Upd72065B, 0x90)]
    public void VersionCommandTraversesTheSelectedBus(Upd765Model model, byte version)
    {
        var chip = Device(model);
        Write(chip, 0x10);
        Assert.Equal(0x10, chip.ReadMainStatus());
        Event(chip);
        Assert.Equal(0xd0, chip.ReadMainStatus());
        Assert.Equal(version, Read(chip));
        Assert.Null(chip.BusData);
        Assert.Equal(0x80, chip.ReadMainStatus());
    }

    [Fact]
    public void DataIsHighImpedanceOutsideOneValidSelectedRead()
    {
        var chip = Device();
        chip.SetBus(false, true, false, false);
        Assert.Null(chip.BusData);
        chip.SetBus(true, true, true, false);
        Assert.Null(chip.BusData);
        chip.SetBus(true, false, false, false);
        Assert.Null(chip.BusData);
        chip.SetBus(true, true, false, false);
        Assert.Equal((byte)0x80, chip.BusData);
        chip.SetBus(false, true, false, false);
        Assert.Null(chip.BusData);
        Assert.Equal(0x80, chip.ReadMainStatus());
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void UnselectedOrStatusRegisterWritesDoNotAcceptACommand(bool selected, bool data)
    {
        var chip = Device();
        chip.SetBus(selected, false, true, data, value: 0x10);
        chip.SetBus(selected, false, false, data);
        chip.Advance(100);
        Assert.Equal(0x80, chip.ReadMainStatus());
    }

    [Fact]
    public void ExtendedWriteSamplesTheFinalActiveDataOnceAtTheTrailingEdge()
    {
        var chip = Device(Upd765Model.Upd765B);
        chip.SetBus(true, false, true, true, value: 0xff);
        chip.Advance(100);
        Assert.Equal(0x80, chip.ReadMainStatus());
        chip.SetBus(true, false, true, true, value: 0x10);
        chip.SetBus(true, false, true, true, value: 0x10);
        chip.Advance(100);
        Assert.Equal(0x80, chip.ReadMainStatus());
        chip.SetBus(true, false, false, true);
        chip.SetBus(true, false, false, true);
        Event(chip);
        Assert.Equal(0x90, Read(chip));
        Assert.Equal(0x80, chip.ReadMainStatus());
    }

    [Fact]
    public void LosingChipSelectBeforeTheStrobeEndsDoesNotInventAWrite()
    {
        var chip = Device();
        chip.SetBus(true, false, true, true, value: 0x10);
        chip.SetBus(false, false, true, true, value: 0x10);
        chip.SetBus(false, false, false, true);
        Assert.Equal(0x80, chip.ReadMainStatus());
    }

    [Fact]
    public void AStretchedResultReadConsumesOneByteOnlyAtTheTrailingEdge()
    {
        var position = 0;
        var chip = RetroMediaLab.Chips.Tests.Shared.Upd765TestCommands.Create(
            _ => (byte)(Upd765Constants.ReadyPin | (position == 0 ? Upd765Constants.TrackZeroPin : 0)),
            (_, direction) => position += direction, clockFrequency: 1_000_000);
        Specify(chip, false);
        Send(chip, 0x0f, 0, 3);
        Wait(chip, () => chip.Irq);
        Send(chip, 8);
        chip.SetBus(true, true, false, true);
        Assert.Equal((byte)0x20, chip.BusData);
        chip.Advance(100);
        chip.SetBus(true, true, false, true);
        Assert.Equal((byte)0x20, chip.BusData);
        Assert.Equal(0xd0, chip.ReadMainStatus());
        chip.SetBus(true, false, false, true);
        Assert.Null(chip.BusData);
        Assert.Equal(0x50, chip.ReadMainStatus());
        Wait(chip, () => (chip.ReadMainStatus() & 0xf0) == 0xd0);
        Assert.Equal(3, Read(chip));
        Assert.Equal(0x80, chip.ReadMainStatus());
    }

    [Fact]
    public void StatusReadDoesNotAcknowledgeTheResultRegister()
    {
        var chip = Device();
        Send(chip, 0xff);
        chip.SetBus(true, true, false, false);
        Assert.Equal((byte)0xd0, chip.BusData);
        chip.SetBus(true, false, false, false);
        Assert.Equal(0x80, Read(chip));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DackForcesTheDataPathAndCannotSubmitACpuCommand(bool chipSelect)
    {
        var chip = Device();
        chip.SetBus(chipSelect, false, true, false, dmaAcknowledge: true, value: 0x10);
        chip.SetBus(chipSelect, false, false, false, dmaAcknowledge: true);
        Assert.Equal(0x80, chip.ReadMainStatus());
        chip.SetBus(chipSelect, true, false, false, dmaAcknowledge: true);
        Assert.Equal((byte)0xff, chip.BusData);
        chip.SetBus(chipSelect, false, false, false, dmaAcknowledge: true);
        Assert.Null(chip.BusData);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MaintainedResetCancelsThePendingStrobeAndBlocksAllAccesses(bool writing)
    {
        var chip = Device();
        Send(chip, 0xff);
        chip.SetBus(true, !writing, writing, true, value: 0x10);
        chip.SetReset(true);
        chip.SetBus(true, false, false, true);
        chip.SetBus(true, true, false, false);
        chip.WriteFifo(0x10);
        chip.WriteDma(0x10);
        chip.SetTerminalCount(true);
        chip.Advance(1_000_000);
        Assert.Null(chip.BusData);
        Assert.Equal(0, chip.ReadMainStatus());
        Assert.Equal(0xff, chip.ReadFifo());
        Assert.Equal(0xff, chip.ReadDma());
        Assert.False(chip.Irq);
        Assert.False(chip.Drq);
        chip.SetReset(false);
        chip.SetBus(true, false, false, true);
        Assert.Equal(0x80, chip.ReadMainStatus());
        Write(chip, 0x10);
        Event(chip);
        Assert.Equal(0x80, Read(chip));
    }

    [Fact]
    public void ResetFromTheInterruptCallbackCannotLeakThePendingWrite()
    {
        var chip = Device();
        chip.InterruptChanged = active => { if (active) chip.SetReset(true); };
        Send(chip, 7, 0);
        Assert.Null(chip.BusData);
        Assert.False(chip.Irq);
        Assert.False(chip.Drq);
        Assert.Equal(0, chip.ReadMainStatus());
        chip.InterruptChanged = null;
        chip.SetReset(false);
        Assert.Equal(0x80, chip.ReadMainStatus());
    }

    [Fact]
    public void PhysicalResetReleaseRaisesReadyInterruptAndSenseInterruptReturnsTheCause()
    {
        var chip = RetroMediaLab.Chips.Tests.Shared.Upd765TestCommands.Create(unit => unit == 2 ? (byte)0x20 : (byte)0,
            (_, _) => { });
        chip.SetReset(true);
        chip.Advance(81920);
        Assert.False(chip.Irq);
        chip.SetReset(false);
        Assert.Equal(7828, chip.NextEventTicks);
        chip.Advance(8071);
        Assert.False(chip.Irq);
        chip.Advance(1);
        Assert.True(chip.Irq);
        Send(chip, 8);
        Assert.Equal(new byte[] { 0xc2, 0 }, Result(chip, 2));
        Assert.False(chip.Irq);
    }

    private static Upd765 Device(Upd765Model model = Upd765Model.Upd765A) => RetroMediaLab.Chips.Tests.Shared.Upd765TestCommands.Create(
        _ => Upd765Constants.ReadyPin | Upd765Constants.TrackZeroPin,
        (_, _) => { }, clockFrequency: 1_000_000, model: model);

    private static void Write(Upd765 chip, byte value)
    {
        chip.SetBus(true, false, true, true, value: value);
        chip.SetBus(true, false, false, true);
    }

    private static byte Read(Upd765 chip)
    {
        chip.SetBus(true, true, false, true);
        var value = Assert.IsType<byte>(chip.BusData);
        chip.SetBus(true, false, false, true);
        return value;
    }
}
