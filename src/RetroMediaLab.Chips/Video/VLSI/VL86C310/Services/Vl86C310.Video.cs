using System.Buffers.Binary;
using RetroMediaLab.Chips.Video.VLSI.VL86C310.Enums;
using RetroMediaLab.Chips.Video.VLSI.VL86C310.Interfaces;
using Vl86C310Constants = RetroMediaLab.Chips.Video.VLSI.VL86C310.Constants.Vl86C310Constants;

namespace RetroMediaLab.Chips.Video.VLSI.VL86C310.Services;

public sealed partial class Vl86C310
{
    private byte[] _drawing = [];
    private byte[] _completed = [];
    private int _drawingWidth;
    private int _drawingHeight;
    private int _completedWidth;
    private int _completedHeight;
    private int _x;
    private int _line;
    private int _fieldPixels;
    private int _fieldParity;
    private uint _videoWord;
    private int _videoBits;
    private uint _cursorWord;
    private int _cursorBits;
    private int _videoWordsFetched;
    private int _videoWordsTaken;

    public byte[] CompletedFrame => _completed;
    public int Width => _completedWidth;
    public int Height => _completedHeight;

    private void PixelClock()
    {
        if (_fieldPixels == 0)
        {
            _cursorFifo.Clear();
            CursorDmaRequest = false;
            CursorFrameStarted?.Invoke();
        }
        if (_x == 0) BeginRaster();
        if (_x == HorizontalSyncEnd)
        {
            RequestVideoData();
            if (CursorRaster && _cursorFifo.Count < Vl86C310Constants.DmaWords / 2) CursorDmaRequest = true;
        }
        var border = _x >= HorizontalBorderStart && _x < HorizontalBorderEnd &&
            _line >= VerticalBorderStart && _line < VerticalBorderEnd;
        var active = DisplayRaster && _x >= HorizontalDisplayStart && _x < HorizontalDisplayEnd;
        var color = active ? NextVideoColor() : _palette[Vl86C310Constants.BorderIndex];
        var cursorPen = NextCursorPixel();
        if (border)
        {
            if (cursorPen != 0) color = _palette[Vl86C310Constants.BorderIndex + cursorPen];
            DrawPixel(color, cursorPen);
        }
        _x++;
        _fieldPixels++;
        if (_x >= HorizontalPeriod) { _x = 0; _line++; }
        if (_fieldPixels < FieldLength) return;
        _fieldPixels = 0;
        _line = 0;
        if (!Interlaced || _fieldParity != 0)
        {
            (_drawing, _completed) = (_completed, _drawing);
            _completedWidth = _drawingWidth;
            _completedHeight = _drawingHeight;
            Frame++;
            PrepareSurface();
        }
        _fieldParity = Interlaced ? _fieldParity ^ 1 : 0;
    }

    private void PrepareSurface()
    {
        var width = HorizontalBorderEnd - HorizontalBorderStart;
        var height = VerticalBorderEnd - VerticalBorderStart;
        _drawingWidth = width > 0 ? width * (HighResolutionMonochrome ? Vl86C310Constants.PixelBytes : 1) : Vl86C310Constants.DefaultWidth;
        _drawingHeight = height > 0 ? height * (Interlaced ? Vl86C310Constants.HorizontalUnits : 1) : Vl86C310Constants.DefaultHeight;
        var length = _drawingWidth * _drawingHeight * Vl86C310Constants.PixelBytes;
        if (_drawing.Length != length) _drawing = new byte[length];
        else Array.Clear(_drawing);
    }

    private void BeginRaster()
    {
        _videoFifo.Clear();
        _videoBits = _cursorBits = _videoWordsFetched = _videoWordsTaken = 0;
        VideoDmaRequest = false;
        if (_line == VerticalDisplayStart)
        {
            VideoFrameStarted?.Invoke();
            ChangeFlyback(false);
        }
        if (_line == VerticalDisplayEnd) ChangeFlyback(true);
    }

    private void ChangeFlyback(bool high)
    {
        if (Flyback == high) return;
        Flyback = high;
        FlybackChanged?.Invoke(high);
    }

    private void RequestVideoData()
    {
        if (DisplayRaster && _videoWordsFetched < VideoWordsPerRaster && _videoFifo.Count <= Vl86C310Constants.VideoFifoWords - Vl86C310Constants.DmaWords)
            VideoDmaRequest = true;
    }

    private int NextVideoColor()
    {
        if (_videoBits == 0)
        {
            _videoFifo.TryTake(out _videoWord);
            _videoBits = Vl86C310Constants.WordBits;
            _videoWordsTaken++;
            if ((_videoWordsTaken & Vl86C310Constants.DmaRequestMask) == DmaTrigger) RequestVideoData();
        }
        var pen = (int)(_videoWord & PixelMask);
        _videoWord >>= BitsPerPixel;
        _videoBits -= BitsPerPixel;
        return BitsPerPixel == Vl86C310Constants.ByteBits ? _extendedPalette[pen] : _palette[pen];
    }

    private int NextCursorPixel()
    {
        if (!CursorRaster || _x < CursorStart || _x >= CursorStart + Vl86C310Constants.CursorPixels) return 0;
        if (_cursorBits == 0)
        {
            _cursorFifo.TryTake(out _cursorWord);
            _cursorBits = Vl86C310Constants.WordBits;
        }
        var pen = (int)(_cursorWord & ((1 << Vl86C310Constants.CursorBits) - 1));
        _cursorWord >>= Vl86C310Constants.CursorBits;
        _cursorBits -= Vl86C310Constants.CursorBits;
        return pen;
    }

    private void DrawPixel(int color, int cursorPen)
    {
        var x = _x - HorizontalBorderStart;
        var y = _line - VerticalBorderStart;
        if (Interlaced) y = y * Vl86C310Constants.HorizontalUnits + _fieldParity;
        if (HighResolutionMonochrome)
        {
            DrawMonochromePixel(x, y, color, cursorPen);
            return;
        }
        if ((uint)x >= (uint)_drawingWidth || (uint)y >= (uint)_drawingHeight) return;
        var index = (y * _drawingWidth + x) * Vl86C310Constants.PixelBytes;
        BinaryPrimitives.WriteUInt32LittleEndian(_drawing.AsSpan(index, Vl86C310Constants.PixelBytes),
            (uint)color | Vl86C310Constants.OpaquePixelAlpha);
    }

    private void DrawMonochromePixel(int x, int y, int color, int cursorPen)
    {
        x *= Vl86C310Constants.PixelBytes;
        if (x < 0 || x + Vl86C310Constants.PixelBytes > _drawingWidth || y < 0 || y >= _drawingHeight) return;
        for (var subpixel = 0; subpixel < Vl86C310Constants.PixelBytes; subpixel++)
        {
            var rgb = cursorPen != 0
                ? cursorPen == Vl86C310Constants.CursorWhitePen ? Vl86C310Constants.WhiteRgb : 0
                : (((color >> Vl86C310Constants.BlueOutputShift) / Vl86C310Constants.PaletteScale >> subpixel) & 1) != 0 ? Vl86C310Constants.WhiteRgb : 0;
            var index = (y * _drawingWidth + x + subpixel) * Vl86C310Constants.PixelBytes;
            _drawing[index] = (byte)rgb;
            _drawing[index + 1] = (byte)(rgb >> Vl86C310Constants.GreenOutputShift);
            _drawing[index + 2] = (byte)(rgb >> Vl86C310Constants.BlueOutputShift);
            _drawing[index + 3] = byte.MaxValue;
        }
    }
}
