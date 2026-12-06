using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Enums;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Interfaces;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Constants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Interfaces;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Services;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Constants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Interfaces;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Services;

namespace RetroMediaLab.Chips.Tests.Controllers.Adaptec.AIC010;

public sealed class Aic010EccTests
{
    [Fact]
    public void ByteTableFollowsPolynomialChangesAndMatchesSerialClocks()
    {
        var bytes = new Aic010Ecc();
        var bits = new Aic010Ecc();
        foreach (uint polynomial in new uint[] { 0x41044185u, 0x04c11db7u, 0x41044185u })
        {
            uint taps = polynomial >> 1;
            for (int register = 0x74; register <= 0x77; register++, taps >>= 8)
            {
                bytes.WritePolynomial(register, (byte)taps);
                bits.WritePolynomial(register, (byte)taps);
            }
            bytes.WriteControl(0xc0);
            bits.WriteControl(0xc0);
            for (int value = 0; value < 256; value++)
            {
                Assert.True(bytes.TryClockDataByte((byte)value));
                for (int bit = 7; bit >= 0; bit--)
                    Assert.True(bits.TryClockDataBit((value & (1 << bit)) != 0));
                Assert.Equal(bits.ReadHighSyndrome(), bytes.ReadHighSyndrome());
                Assert.Equal(bits.ReadMiddleSyndrome(), bytes.ReadMiddleSyndrome());
            }
            Assert.Equal(ReadFull(bits), ReadFull(bytes));
        }
    }

    [Theory]
    [InlineData(0x41044185u)]
    [InlineData(0x04c11db7u)]
    public void RegisterChangesDuringAFieldPreserveEverySerialEdge(uint polynomial)
    {
        var ecc = Create(polynomial);
        var taps = polynomial >> 1;
        uint syndrome = 0;
        // Sweep all control encodings, including reset/clear and the undocumented
        // length. Unlike a byte-only check, observe the syndrome after every bit.
        for (var control = 0; control <= byte.MaxValue; control++)
        {
            ecc.WriteControl((byte)control);
            if ((control & 0x28) != 0) syndrome = 0;
            var length = control & 0xc0;
            var mask = length switch { 0 => 0xffff0000u, 0x40 => 0xffffff00u, 0xc0 => uint.MaxValue, _ => 0u };
            var lowBit = length switch { 0 => 16, 0x40 => 8, _ => 0 };
            var enabled = (control & 0x20) == 0 && length != 0x80;
            for (var bit = 0; bit < 19; bit++)
            {
                if (bit == 7)
                {
                    var register = control & 3;
                    var value = (byte)(control * 73 + 19);
                    ecc.WritePolynomial(0x74 + register, value);
                    var shift = register * 8;
                    taps = ((taps & ~(0xffu << shift)) | ((uint)value << shift)) & 0x7fffffffu;
                }
                var input = ((control * 17 + bit * 29) & 4) != 0;
                Assert.Equal(enabled, ecc.TryClockDataBit(input));
                if (enabled)
                {
                    if ((control & 8) != 0) syndrome = 0;
                    else if ((control & 4) != 0) syndrome = (syndrome << 1) | (input ? 1u : 0u);
                    else
                    {
                        var feedback = ((syndrome >> 31) != 0) ^ input;
                        var effective = ((((taps << 1) | 1u) & mask) | (1u << lowBit));
                        syndrome = ((syndrome << 1) ^ (feedback ? effective : 0u)) & mask;
                    }
                }
                var visible = syndrome & mask;
                Assert.Equal((taps << 1) | 1u, ecc.Polynomial);
                Assert.Equal((byte)(visible >> 24), ecc.ReadHighSyndrome());
                Assert.Equal((byte)(((visible >> 16) & ~1u) | ((visible & 0x1ffff) != 0 ? 1u : 0u)), ecc.ReadMiddleSyndrome());
                Assert.Equal((syndrome & 0x80000000) != 0, ecc.SerialOutput);
                Assert.Equal(enabled && visible == 0, ecc.CheckPassed);
            }
            if (control % 19 == 0)
            {
                ecc.Reset();
                syndrome = 0;
                Assert.False(ecc.TryClockDataBit(true));
                Assert.False(ecc.CheckPassed);
                Assert.Equal((taps << 1) | 1u, ecc.Polynomial);
            }
        }
    }

    [Fact]
    public void ResetPublishesOnlyChangedLevelsAfterUpdatingItsRegisters()
    {
        var ecc = new Aic010Ecc();
        var levels = new List<bool>();
        ecc.ResetChanged += active => { Assert.Equal(ecc.ResetAsserted, active); levels.Add(active); };
        ecc.Reset();
        Assert.Empty(levels);
        ecc.WriteControl(0xc0);
        ecc.WriteControl(0xc0);
        ecc.Reset();
        ecc.Reset();
        Assert.Equal(new[] { false, true }, levels);
    }

    [Theory]
    [InlineData("A1FE00000000", 0x99b7f53eu)]
    [InlineData("A1FE00123480", 0xcfffce8fu)]
    [InlineData("313233343536373839", 0xffe64cebu)]
    public void ProgrammedFirmwareTapsProduceIndependentAdaptecVectors(string hex, uint expected)
    {
        var ecc = Create(0x41044185);
        foreach (var value in Convert.FromHexString(hex)) Assert.True(ecc.TryClockDataByte(value));
        Assert.Equal(expected, ReadFull(ecc));
    }

    [Theory]
    [InlineData(0x00, 0x10210000u, 0x31c30000u)]
    [InlineData(0x40, 0x864cfb00u, 0xcde70300u)]
    [InlineData(0xc0, 0x41044185u, 0xffe64cebu)]
    public void DocumentedLengthsMatchKnownZeroInitialisedCrcVectors(byte control, uint polynomial, uint expected)
    {
        var ecc = Create(polynomial);
        ecc.WriteControl(control);
        foreach (var value in "123456789"u8) Assert.True(ecc.TryClockDataByte(value));
        Assert.Equal(expected, ReadFull(ecc));
    }

    [Theory]
    [InlineData(0u, 0)]
    [InlineData(1u, 1)]
    [InlineData(0x10000u, 1)]
    [InlineData(0x20000u, 2)]
    [InlineData(0x12345678u, 0x35)]
    [InlineData(0xff000000u, 0)]
    public void SerialLoadingAndMiddleReadCombineUpperByteWithLowSeventeenBitOr(uint syndrome, byte expectedMiddle)
    {
        var ecc = new Aic010Ecc();
        LoadSerial(ecc, syndrome);
        Assert.Equal(expectedMiddle, ecc.ReadMiddleSyndrome());
        Assert.Equal((byte)(syndrome >> 24), ecc.ReadHighSyndrome());
        Assert.Equal(syndrome, ReadFull(ecc));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void SoftwareShiftRequiresInactiveReadAndWriteGates(bool readGate, bool writeGate)
    {
        var ecc = Create(0x41044185);
        ecc.WriteControl(0xc7);
        Assert.False(ecc.TryClockReference(readGate, writeGate));
        Assert.Equal(0u, ReadFull(ecc));
    }

    [Fact]
    public void SoftwareShiftWaitsForReferenceAndGeneratesOnlyOnePulsePerRequest()
    {
        var ecc = Create(0x41044185);
        ecc.WriteControl(0xc7);
        Assert.Equal(0, ecc.ReadMiddleSyndrome());
        Assert.True(ecc.TryClockReference(false, false));
        Assert.False(ecc.TryClockReference(false, false));
        Assert.Equal(1u, ReadFull(ecc));
    }

    [Fact]
    public void ClearHoldsSyndromeAtZeroAcrossDataAndSoftwareClocksUntilReleased()
    {
        var ecc = Create(0x41044185);
        Assert.True(ecc.TryClockDataByte(0xff));
        ecc.WriteControl(0xcc);
        Assert.True(ecc.TryClockDataByte(0xff));
        ecc.WriteControl(0xcf);
        Assert.True(ecc.TryClockReference(false, false));
        Assert.Equal(0u, ReadFull(ecc));
        ecc.WriteControl(0xc0);
        Assert.True(ecc.TryClockDataByte(0xff));
        Assert.NotEqual(0u, ReadFull(ecc));
    }

    [Fact]
    public void ExternalResetPreservesTapsAndHoldsDataflowUntilControlReleasesReset()
    {
        var ecc = Create(0x41044185);
        Assert.True(ecc.TryClockDataByte(0x55));
        ecc.Reset();
        Assert.True(ecc.ResetAsserted);
        Assert.Equal(0x41044185u, ecc.Polynomial);
        Assert.Equal(0, ecc.ReadHighSyndrome());
        Assert.False(ecc.TryClockDataByte(0xff));
        ecc.WriteControl(0xc0);
        foreach (var value in "123456789"u8) Assert.True(ecc.TryClockDataByte(value));
        Assert.Equal(0xffe64cebu, ReadFull(ecc));
    }

    [Fact]
    public void HighestPolynomialRegisterIgnoresItsUnusedHighBitAndOtherBytesArePreserved()
    {
        var ecc = Create(0x41044185);
        ecc.WritePolynomial(0x77, 0xa0);
        Assert.Equal(0x41044185u, ecc.Polynomial);
        ecc.WritePolynomial(0x75, 0);
        Assert.Equal(0x41040185u, ecc.Polynomial);
        Assert.Throws<ArgumentOutOfRangeException>(() => ecc.WritePolynomial(0x73, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => ecc.WritePolynomial(0x78, 0));
    }

    [Fact]
    public void UndocumentedLengthIsExplicitlyReportedWithoutInventingNewSyndromeBits()
    {
        var ecc = Create(0x41044185);
        LoadSerial(ecc, 0x12345678);
        ecc.WriteControl(0x80);
        Assert.False(ecc.IsLengthDocumented);
        Assert.False(ecc.TryClockDataByte(0xff));
        Assert.Equal(0x12345678u, ReadFull(ecc));
    }

    [Fact]
    public void FeedbackDisabledClocksAreAnActualShiftRegister()
    {
        var ecc = Create(0x41044185);
        ecc.WriteControl(0xc4);
        foreach (var value in new byte[] { 0x12, 0x34, 0x56, 0x78 }) Assert.True(ecc.TryClockDataByte(value));
        Assert.Equal(0x12345678u, ReadFull(ecc));
    }

    [Fact]
    public void DataClockDoesNotAllocate()
    {
        var ecc = Create(0x41044185);
        for (var i = 0; i < 1000; i++) ecc.TryClockDataByte((byte)i);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 10000; i++) ecc.TryClockDataByte((byte)i);
        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }




    private static Aic010Ecc Create(uint polynomial)
    {
        var ecc = new Aic010Ecc();
        var taps = polynomial >> 1;
        for (var register = 0x74; register <= 0x77; register++, taps >>= 8)
            ecc.WritePolynomial(register, (byte)taps);
        ecc.WriteControl(0xc0);
        return ecc;
    }

    private static void LoadSerial(Aic010Ecc ecc, uint value)
    {
        ecc.WriteControl(0xc8);
        for (var bit = 31; bit >= 0; bit--)
        {
            ecc.WriteControl((byte)(0xc6 | ((value >> bit) & 1)));
            Assert.True(ecc.TryClockReference(false, false));
        }
    }

    private static uint ReadFull(Aic010Ecc ecc)
    {
        ecc.WriteControl(0xc4);
        uint result = 0;
        for (var index = 0; index < 4; index++)
        {
            result = (result << 8) | ecc.ReadHighSyndrome();
            for (var shift = 0; shift < 8; shift++)
            {
                ecc.WriteControl(0xc6);
                Assert.True(ecc.TryClockReference(false, false));
            }
        }
        return result;
    }
}
