using RetroMediaLab.Chips.Common.Memory;
using System.Diagnostics;


namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal static unsafe partial class PowerVr2Ta
{
    private enum TaState : byte
    {
        NoList,
        PolygonListVertex32,
        PolygonListVertex64,
        ModifierVolumeListVertex64,
        PolygonListHeader64Vertex32,
        PolygonListHeader64Vertex64,
        PolygonListVertex64SecondHalf,
        ModifierVolumeListVertex64SecondHalf
    }

    private static readonly object TransitionGate = new();
    private static byte[]? _transitions;

    internal static byte[] GetTransitions(PvrGraphicsModule module)
    {
        lock (TransitionGate)
            return _transitions ??= FillFsm(module);
    }

    private static void FillFsm(PvrGraphicsModule module, byte[] stateMachine, TaState state, int parameterType, int objectType,
        TaState next, uint process = 0, uint size64 = 0)
    {
        for (int i = 0; i < 8; i++)
        {
            if (parameterType != -1)
                i = parameterType;

            for (int j = 0; j < 32; j++)
            {
                if (objectType != -1)
                    j = objectType;
                int index = ((int)state << 8) + (i << 5) + j;
                module.Verify(stateMachine[index] == 0x80 + (int)state);
                stateMachine[index] = (byte)((uint)next | process * 16);
                if (objectType != -1)
                    break;
            }

            if (parameterType != -1)
                break;
        }
    }

    private static byte[] FillFsm(PvrGraphicsModule module)
    {
        var stateMachine = new byte[2049];
        for (int i = 0; i < 2048; i++)
            stateMachine[i] = (byte)((i >> 8) | 0x80);

        for (uint i = 0; i < 8; i++)
        {
            switch (i)
            {
                case ParamType_End_Of_List:
                    FillFsm(module, stateMachine, TaState.NoList, (int)i, -1, TaState.NoList, 1);
                    FillFsm(module, stateMachine, TaState.PolygonListVertex32, (int)i, -1, TaState.NoList, 1);
                    FillFsm(module, stateMachine, TaState.PolygonListVertex64, (int)i, -1, TaState.NoList, 1);
                    FillFsm(module, stateMachine, TaState.ModifierVolumeListVertex64, (int)i, -1, TaState.NoList, 1);
                    break;

                case ParamType_User_Tile_Clip:
                case ParamType_Object_List_Set:
                    FillFsm(module, stateMachine, TaState.NoList, (int)i, -1, TaState.NoList);
                    FillFsm(module, stateMachine, TaState.PolygonListVertex32, (int)i, -1, TaState.PolygonListVertex32);
                    FillFsm(module, stateMachine, TaState.PolygonListVertex64, (int)i, -1, TaState.PolygonListVertex64);
                    FillFsm(module, stateMachine, TaState.ModifierVolumeListVertex64, (int)i, -1, TaState.ModifierVolumeListVertex64);
                    break;

                case 3:
                case 6:
                    break;

                case ParamType_Polygon_or_Modifier_Volume:
                    for (int k = 0; k < 32; k++)
                    {
                        uint uid = TaTypeLut.Instance.Table[k * 4];
                        uint vertexType = uid & 0x7f;
                        bool vertex64 = vertexType is 5 or 6 or 11 or 12 or 13 or 14;
                        bool parameter64 = (uid >> 31) != 0;

                        TaState next = parameter64
                            ? (vertex64 ? TaState.PolygonListHeader64Vertex64 : TaState.PolygonListHeader64Vertex32)
                            : (vertex64 ? TaState.PolygonListVertex64 : TaState.PolygonListVertex32);

                        FillFsm(module, stateMachine, TaState.PolygonListVertex32, (int)i, k, next, 0, parameter64 ? 1u : 0u);
                        FillFsm(module, stateMachine, TaState.PolygonListVertex64, (int)i, k, next, 0, parameter64 ? 1u : 0u);
                    }
                    FillFsm(module, stateMachine, TaState.ModifierVolumeListVertex64, (int)i, -1, TaState.ModifierVolumeListVertex64);
                    FillFsm(module, stateMachine, TaState.NoList, (int)i, -1, TaState.NoList, 1);
                    break;

                case ParamType_Sprite:
                    FillFsm(module, stateMachine, TaState.PolygonListVertex32, (int)i, -1, TaState.PolygonListVertex64);
                    FillFsm(module, stateMachine, TaState.PolygonListVertex64, (int)i, -1, TaState.PolygonListVertex64);
                    FillFsm(module, stateMachine, TaState.NoList, (int)i, -1, TaState.NoList, 1);
                    break;

                case ParamType_Vertex_Parameter:
                    FillFsm(module, stateMachine, TaState.PolygonListVertex32, (int)i, -1, TaState.PolygonListVertex32, 0, 0);
                    FillFsm(module, stateMachine, TaState.PolygonListVertex64, (int)i, -1, TaState.PolygonListVertex64SecondHalf, 0, 1);
                    FillFsm(module, stateMachine, TaState.ModifierVolumeListVertex64, (int)i, -1, TaState.ModifierVolumeListVertex64SecondHalf, 0, 1);
                    break;
            }
        }

        FillFsm(module, stateMachine, TaState.PolygonListHeader64Vertex32, -1, -1, TaState.PolygonListVertex32);
        FillFsm(module, stateMachine, TaState.PolygonListHeader64Vertex64, -1, -1, TaState.PolygonListVertex64);
        FillFsm(module, stateMachine, TaState.PolygonListVertex64SecondHalf, -1, -1, TaState.PolygonListVertex64);
        FillFsm(module, stateMachine, TaState.ModifierVolumeListVertex64SecondHalf, -1, -1, TaState.ModifierVolumeListVertex64);
        return stateMachine;
    }

    private static readonly PvrInterrupt[] ListEndInterrupt =
    [
        PvrInterrupt.Opaque,
        PvrInterrupt.OpaqueMod,
        PvrInterrupt.Trans,
        PvrInterrupt.TransMod,
        PvrInterrupt.PunchThru
    ];

    private static void HandleCommand(PvrGraphicsModule module, uint transition)
    {
        var data = (Ta_Dma*)(module.Contexts.CurrentData.ThdData - 32);
        uint command = transition >> 4;
        transition &= 7;
        if (command != 8)
        {
            if (data->pcw.ParaType == ParamType_End_Of_List)
            {
                if (module.Contexts.CurrentList == 7)
                    module.Contexts.CurrentList = data->pcw.ListType;

                if (module.IsGeometryEnabled)
                    module.RaiseInterrupt(ListEndInterrupt[module.Contexts.CurrentList], secondary: true);
                else
                    module.RaiseInterrupt(ListEndInterrupt[module.Contexts.CurrentList]);
                module.Contexts.CurrentList = 7;
                transition = (uint)TaState.NoList;
            }
            else if (data->pcw.ParaType == ParamType_Polygon_or_Modifier_Volume)
            {
                if (module.Contexts.CurrentList == 7)
                    module.Contexts.CurrentList = data->pcw.ListType;

                if (!IsModVolList(module.Contexts.CurrentList))
                    transition = (uint)TaState.PolygonListVertex32;
                else
                    transition = (uint)TaState.ModifierVolumeListVertex64;
            }
            else if (data->pcw.ParaType == ParamType_Sprite)
            {
                if (module.Contexts.CurrentList == 7)
                    module.Contexts.CurrentList = data->pcw.ListType;

                transition = (uint)TaState.PolygonListVertex32;
            }
            else
            {
                module.Fail("WTF ?\n");
            }
        }

        uint input = (transition << 8) | (data->pcw.ParaType << 5) | ((uint)data->pcw.obj_ctrl >> 2) % 32;
        module.Contexts.CurrentState = (byte)(module.TaTransitions[input] & 0xf);
        module.Verify(module.Contexts.CurrentState <= 7);
    }

    private static uint OpbSize(uint value) => value == 0 ? 0 : 16u << (int)value;

    private static void MarkObjectListBlocks(PvrGraphicsModule module, uint renderPass)
    {
        PvrTaVertexParser.GetRegionTileAddressAndSize(module, out uint address, out uint tileSize);
        address += tileSize * renderPass;
        uint opbAddress = PvrMemory.Read32<uint>(module, address + 4);
        bool emptyOpaqueList = (opbAddress & 0x80000000) != 0;

        address = module.Registers.TA_OL_BASE;
        uint tileCount = (module.Registers.TA_GLOB_TILE_CLIP.tile_y_num + 1) * (module.Registers.TA_GLOB_TILE_CLIP.tile_x_num + 1);
        uint opBlockSize = OpbSize(module.Registers.TA_ALLOC_CTRL & 3);
        if (emptyOpaqueList)
            address += opBlockSize * tileCount;
        if (opBlockSize == 0 || emptyOpaqueList)
        {
            address += OpbSize((module.Registers.TA_ALLOC_CTRL >> 4) & 3) * tileCount;
            opBlockSize = OpbSize((module.Registers.TA_ALLOC_CTRL >> 8) & 3);
            if (opBlockSize == 0)
            {
                address += OpbSize((module.Registers.TA_ALLOC_CTRL >> 12) & 3) * tileCount;
                opBlockSize = OpbSize((module.Registers.TA_ALLOC_CTRL >> 16) & 3);
                if (opBlockSize == 0)
                {
                    Trace.TraceInformation("markObjectListBlocks: all lists are empty");
                    return;
                }
            }
        }

        for (uint y = 0; y <= module.Registers.TA_GLOB_TILE_CLIP.tile_y_num; y++)
        {
            for (uint x = 0; x <= module.Registers.TA_GLOB_TILE_CLIP.tile_x_num; x++)
            {
                PvrMemory.Write32(module, address, module.Registers.TA_OL_BASE);
                address += opBlockSize;
            }
        }
    }

    internal static void VertexListInit(PvrGraphicsModule module, bool continuation)
    {
        if (!continuation)
            module.Contexts.RenderPass = 0;
        else
            module.Contexts.RenderPass++;
        module.Contexts.SetCurrentTarc(module.Registers.TA_OL_BASE);
        module.Contexts.CurrentData.ClearPartial();
        MarkObjectListBlocks(module, module.Contexts.RenderPass);

        module.Contexts.CurrentState = (byte)TaState.NoList;
        module.Contexts.CurrentList = 7;
        if (module.IsGeometryEnabled)
            module.Parser.ParseReset();
    }

    internal static void VertexSoftReset(PvrGraphicsModule module) => module.Contexts.CurrentState = (byte)TaState.NoList;

    private static void ThreadData32(PvrGraphicsModule module, MemoryBurst32* data)
    {
        if (module.Contexts.CurrentContext is null)
        {
            Trace.TraceInformation("Warning: data sent to TA prior to ListInit. Ignored");
            return;
        }
        if (module.Contexts.CurrentData.End() - module.Contexts.CurrentData.ThdRoot >= TaDataSize)
        {
            Trace.TraceInformation("Warning: TA data buffer overflow");
            module.RaiseInterrupt(PvrInterrupt.MatrNoMem);
            return;
        }

        var destination = (MemoryBurst32*)module.Contexts.CurrentData.ThdData;
        PCW control = *(PCW*)data;
        *destination = *data;
        module.Contexts.CurrentData.ThdData += 32;

        uint input = ((uint)module.Contexts.CurrentState << 8) | (control.ParaType << 5) | (((uint)control.obj_ctrl >> 2) & 31);
        uint transition = module.TaTransitions[input];
        module.Contexts.CurrentState = (byte)transition;
        bool mustHandle = (transition & 0xf0) != 0;
        if (!mustHandle)
            return;
        else
            HandleCommand(module, transition);
    }

    internal static void VertexData32(PvrGraphicsModule module, MemoryBurst32* data) => ThreadData32(module, data);

    public static void VertexData(PvrGraphicsModule module, MemoryBurst32* data, uint count)
    {
        while (count >= 4)
        {
            ThreadData32(module, data);
            data++;
            ThreadData32(module, data);
            data++;
            ThreadData32(module, data);
            data++;
            ThreadData32(module, data);
            data++;
            count -= 4;
        }
        while (count > 0)
        {
            ThreadData32(module, data);
            data++;
            count--;
        }
    }
}

internal sealed partial class TaTypeLut
{
    private static uint PolygonDataTypeId(PCW control)
    {
        if (control.Texture != 0)
        {
            if (control.Volume == 0)
            {
                if (control.Col_Type == 0)
                {
                    if (control.UV_16bit == 0)
                        return 3;
                    else
                        return 4;
                }
                else if (control.Col_Type == 1)
                {
                    if (control.UV_16bit == 0)
                        return 5;
                    else
                        return 6;
                }
                else
                {
                    if (control.UV_16bit == 0)
                        return 7;
                    else
                        return 8;
                }
            }
            else
            {
                if (control.Col_Type == 0)
                {
                    if (control.UV_16bit == 0)
                        return 11;
                    else
                        return 12;
                }
                else if (control.Col_Type == 1)
                {
                    return InvalidType;
                }
                else
                {
                    if (control.UV_16bit == 0)
                        return 13;
                    else
                        return 14;
                }
            }
        }
        else
        {
            if (control.Volume == 0)
            {
                if (control.Col_Type == 0)
                    return 0;
                else if (control.Col_Type == 1)
                    return 1;
                else
                    return 2;
            }
            else
            {
                if (control.Col_Type == 0)
                    return 9;
                else if (control.Col_Type == 1)
                    return InvalidType;
                else
                    return 10;
            }
        }
    }

    private static uint PolygonHeaderTypeSize(PCW control)
    {
        if (control.Volume == 0)
        {
            if (control.Col_Type < 2)
            {
                return 0 | 0;
            }
            else if (control.Col_Type == 2)
            {
                if (control.Texture != 0)
                {
                    if (control.Offset != 0)
                        return 2 | 0x80;
                    else
                        return 1 | 0;
                }
                else
                {
                    return 1 | 0;
                }
            }
            else
            {
                return 0 | 0;
            }
        }
        else
        {
            if (control.Col_Type == 0)
                return 3 | 0;
            else if (control.Col_Type == 2)
                return 4 | 0x80;
            else if (control.Col_Type == 3)
                return 3 | 0;
            else
                return InvalidType;
        }
    }

    private TaTypeLut()
    {
        for (int i = 0; i < 256; i++)
        {
            var control = new PCW { obj_ctrl = (byte)i };
            uint value = PolygonDataTypeId(control);
            uint type = PolygonHeaderTypeSize(control);

            if ((type & 0x80) != 0)
                value |= PowerVr2Ta.SZ64 << 30;
            else
                value |= PowerVr2Ta.SZ32 << 30;

            value |= (type & 0x7f) << 8;
            Table[i] = value;
        }
    }
}
