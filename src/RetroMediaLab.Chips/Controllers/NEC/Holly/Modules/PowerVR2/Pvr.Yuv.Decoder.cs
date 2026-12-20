using RetroMediaLab.Chips.Common.Memory;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using static RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.PvrRegisters;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal sealed unsafe class PvrYuvDecoder
{
    internal PvrGraphicsModule Module { get; }

    internal PvrYuvDecoder(PvrGraphicsModule module) => Module = module;

    private readonly MemoryBurst32[] YuvTempData = new MemoryBurst32[512 / sizeof(MemoryBurst32)];
    private uint _yuvDest;
    private uint _yuvBlockCount;
    private uint _yuvXCurrent;
    private uint _yuvYCurrent;
    private uint _yuvXSize;
    private uint _yuvYSize;
    private uint _yuvIndex;

    internal void Init()
    {
        _yuvXCurrent = 0;
        _yuvYCurrent = 0;
        _yuvDest = Module.Registers.TA_YUV_TEX_BASE & Module.VramMask;
        Module.Registers.TA_YUV_TEX_CNT = 0;
        _yuvBlockCount = (Module.Registers.TA_YUV_TEX_CTRL.yuv_u_size + 1) * (Module.Registers.TA_YUV_TEX_CTRL.yuv_v_size + 1);
        if (Module.Registers.TA_YUV_TEX_CTRL.yuv_tex == 1)
            Trace.TraceWarning("YUV: Not supported configuration yuv_tex=1");

        _yuvXSize = (Module.Registers.TA_YUV_TEX_CTRL.yuv_u_size + 1) * 16;
        _yuvYSize = (Module.Registers.TA_YUV_TEX_CTRL.yuv_v_size + 1) * 16;
        _yuvIndex = 0;
    }

    private static void YuvBlock8X8(byte* inputUv, byte* inputY, byte* output, uint widthInPixels)
    {
        byte* line0 = output;
        byte* line1 = output + widthInPixels * 2;
        for (int y = 0; y < 8; y += 2)
        {
            for (int x = 0; x < 8; x += 2)
            {
                byte u = inputUv[0];
                byte v = inputUv[64];

                line0[0] = u;
                line0[1] = inputY[0];
                line0[2] = v;
                line0[3] = inputY[1];
                line1[0] = u;
                line1[1] = inputY[8];
                line1[2] = v;
                line1[3] = inputY[9];

                inputUv += 1;
                inputY += 2;
                line0 += 4;
                line1 += 4;
            }

            inputY += 8;
            inputUv += 4;
            line0 += widthInPixels * 4 - 8 * 2;
            line1 += widthInPixels * 4 - 8 * 2;
        }
    }

    private static void YuvBlock384(byte* input, byte* output, uint widthInPixels)
    {
        byte* inputUv = input;
        byte* inputY = input + 128;
        byte* destination = output;

        YuvBlock8X8(inputUv, inputY, destination, widthInPixels);
        YuvBlock8X8(inputUv + 4, inputY + 64, destination + 8 * 2, widthInPixels);
        YuvBlock8X8(inputUv + 32, inputY + 128, destination + widthInPixels * 8 * 2, widthInPixels);
        YuvBlock8X8(inputUv + 36, inputY + 192, destination + widthInPixels * 8 * 2 + 8 * 2, widthInPixels);
    }

    private void YuvConvertMacroBlock(byte* data)
    {
        Module.Registers.TA_YUV_TEX_CNT++;
        uint start = _yuvDest & Module.VramMask;
        uint pitch = _yuvXSize * 2;
        uint size = Module.VramSize;
        byte* vram = Module.VramPointer;
        if ((ulong)start + 15UL * pitch + 32 <= size)
        {
            lock (Module.VramProtection.VramLock)
            {
                for (uint row = 0; row < 16; row++)
                    Module.VramProtection.PrepareManagedWriteLocked(start + row * pitch, 32);
                YuvBlock384(data, vram + start, _yuvXSize);
            }
        }
        else
        {
            byte* tile = stackalloc byte[16 * 32];
            YuvBlock384(data, tile, 16);
            for (uint row = 0; row < 16; row++)
            {
                uint offset = (start + row * pitch) & Module.VramMask;
                int first = (int)Math.Min(32u, size - offset);
                ReadOnlySpan<byte> pixels = new(tile + row * 32, 32);
                lock (Module.VramProtection.VramLock)
                {
                    Module.VramProtection.PrepareManagedWriteLocked(offset, (uint)first);
                    pixels[..first].CopyTo(new Span<byte>(vram + offset, first));
                    if (first < 32)
                    {
                        Module.VramProtection.PrepareManagedWriteLocked(0, (uint)(32 - first));
                        pixels[first..].CopyTo(new Span<byte>(vram, 32 - first));
                    }
                }
            }
        }
        _yuvDest += 32;

        _yuvXCurrent += 16;
        if (_yuvXCurrent == _yuvXSize)
        {
            _yuvDest += 15 * _yuvXSize * 2;
            _yuvXCurrent = 0;
            _yuvYCurrent += 16;
            if (_yuvYCurrent == _yuvYSize)
                _yuvYCurrent = 0;
        }

        if (_yuvBlockCount == Module.Registers.TA_YUV_TEX_CNT)
            Module.RaiseInterrupt(PvrInterrupt.YuvDma);
    }

    internal void WriteData(MemoryBurst32* data, uint count)
    {
        if (_yuvBlockCount == 0)
        {
            Trace.TraceWarning("YUV_data: YUV decoder not inited");
            return;
        }

        if (_yuvBlockCount == Module.Registers.TA_YUV_TEX_CNT)
            Init();

        uint blockSize = Module.Registers.TA_YUV_TEX_CTRL.yuv_form == 0 ? 384u : 512u;
        if (blockSize != 384)
        {
            Trace.TraceWarning("YUV_data: block size 512 not supported");
            return;
        }

        blockSize /= (uint)sizeof(MemoryBurst32);
        fixed (MemoryBurst32* temporary = YuvTempData)
        {
            while (count != 0)
            {
                if (_yuvIndex + count >= blockSize)
                {
                    uint remaining = blockSize - _yuvIndex;
                    if (_yuvIndex == 0)
                    {
                        YuvConvertMacroBlock((byte*)data);
                    }
                    else
                    {
                        NativeMemory.Copy(data, temporary + _yuvIndex, remaining * (uint)sizeof(MemoryBurst32));
                        YuvConvertMacroBlock((byte*)temporary);
                        _yuvIndex = 0;
                    }

                    data += remaining;
                    count -= remaining;
                }
                else
                {
                    NativeMemory.Copy(data, temporary + _yuvIndex, count * (uint)sizeof(MemoryBurst32));
                    _yuvIndex += count;
                    count = 0;
                }
            }
        }
    }

    internal void Serialize(BinaryWriter writer)
    {
        writer.Write(MemoryMarshal.AsBytes(YuvTempData.AsSpan()));
        writer.Write(_yuvDest);
        writer.Write(_yuvBlockCount);
        writer.Write(_yuvXCurrent);
        writer.Write(_yuvYCurrent);
        writer.Write(_yuvXSize);
        writer.Write(_yuvYSize);
        writer.Write(_yuvIndex);
    }

    internal void Deserialize(BinaryReader reader)
    {
        reader.BaseStream.ReadExactly(MemoryMarshal.AsBytes(YuvTempData.AsSpan()));
        _yuvDest = reader.ReadUInt32();
        _yuvBlockCount = reader.ReadUInt32();
        _yuvXCurrent = reader.ReadUInt32();
        _yuvYCurrent = reader.ReadUInt32();
        _yuvXSize = reader.ReadUInt32();
        _yuvYSize = reader.ReadUInt32();
        _yuvIndex = reader.ReadUInt32();
    }

    internal void Reset()
    {
        Array.Clear(YuvTempData);
        _yuvDest = 0;
        _yuvBlockCount = 0;
        _yuvXCurrent = 0;
        _yuvYCurrent = 0;
        _yuvXSize = 0;
        _yuvYSize = 0;
        _yuvIndex = 0;
    }

}
