using RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.MegaCd.Hardware;
internal sealed partial class Scd
{
    public void ApplyMemoryMapping(MceMemoryMapping mapping)
    {
        switch (mapping)
        {
            case MceMemoryMapping.MainProgramRamDirect:
                for (int i = cd_boot + 2; i < cd_boot + 4; i++)
                {
                    memory_map[i].read8 = memory_map[i].read16 = null;
                    memory_map[i].write8 = memory_map[i].write16 = null;
                    zbank_memory_map[i].read = null;
                    zbank_memory_map[i].write = null;
                }

                break;
            case MceMemoryMapping.MainProgramRamOpenBus:
                for (int i = cd_boot + 2; i < cd_boot + 4; i++)
                {
                    memory_map[i].read8 = _mappedM68kReadBus8;
                    memory_map[i].read16 = _mappedM68kReadBus16;
                    memory_map[i].write8 = _mappedM68kUnused8W;
                    memory_map[i].write16 = _mappedM68kUnused16W;
                    zbank_memory_map[i].read = _mappedZbankUnusedR;
                    zbank_memory_map[i].write = _mappedZbankUnusedW;
                }

                break;
            case MceMemoryMapping.MainWordRamBank1:
            {
                for (int i = cd_boot + 32; i < cd_boot + 34; i++)
                {
                    memory_map[i].@base = word_ram[1] + ((i & 1) << 16);
                }

                break;
            }

            case MceMemoryMapping.MainCellRamBank1:
            {
                for (int i = cd_boot + 34; i < cd_boot + 36; i++)
                {
                    memory_map[i].read8 = _mappedCellRam1Read8;
                    memory_map[i].read16 = _mappedCellRam1Read16;
                    memory_map[i].write8 = _mappedCellRam1Write8;
                    memory_map[i].write16 = _mappedCellRam1Write16;
                    zbank_memory_map[i].read = _mappedCellRam1Read8;
                    zbank_memory_map[i].write = _mappedCellRam1Write8;
                }

                break;
            }

            case MceMemoryMapping.SubDotRamBank0:
            {
                for (int i = 8; i < 12; i++)
                {
                    sub_memory_map[i].read8 = _mappedDotRam0Read8;
                    sub_memory_map[i].read16 = _mappedDotRam0Read16;
                    sub_memory_map[i].write8 = _mappedDotRam0Write8;
                    sub_memory_map[i].write16 = _mappedDotRam0Write16;
                }

                break;
            }

            case MceMemoryMapping.SubWordRamBank0:
            {
                for (int i = 12; i < 14; i++)
                {
                    sub_memory_map[i].@base = word_ram[0] + ((i & 1) << 16);
                }

                break;
            }

            case MceMemoryMapping.MainWordRamBank0:
            {
                for (int i = cd_boot + 32; i < cd_boot + 34; i++)
                {
                    memory_map[i].@base = word_ram[0] + ((i & 1) << 16);
                }

                break;
            }

            case MceMemoryMapping.MainCellRamBank0:
            {
                for (int i = cd_boot + 34; i < cd_boot + 36; i++)
                {
                    memory_map[i].read8 = _mappedCellRam0Read8;
                    memory_map[i].read16 = _mappedCellRam0Read16;
                    memory_map[i].write8 = _mappedCellRam0Write8;
                    memory_map[i].write16 = _mappedCellRam0Write16;
                    zbank_memory_map[i].read = _mappedCellRam0Read8;
                    zbank_memory_map[i].write = _mappedCellRam0Write8;
                }

                break;
            }

            case MceMemoryMapping.SubDotRamBank1:
            {
                for (int i = 8; i < 12; i++)
                {
                    sub_memory_map[i].read8 = _mappedDotRam1Read8;
                    sub_memory_map[i].read16 = _mappedDotRam1Read16;
                    sub_memory_map[i].write8 = _mappedDotRam1Write8;
                    sub_memory_map[i].write16 = _mappedDotRam1Write16;
                }

                break;
            }

            case MceMemoryMapping.SubWordRamBank1:
            {
                for (int i = 12; i < 14; i++)
                {
                    sub_memory_map[i].@base = word_ram[1] + ((i & 1) << 16);
                }

                break;
            }

            case MceMemoryMapping.MainWordRamOpenBus:
            {
                for (int i = cd_boot + 32; i < cd_boot + 36; i++)
                {
                    memory_map[i].read8 = _mappedM68kReadBus8;
                    memory_map[i].read16 = _mappedM68kReadBus16;
                    memory_map[i].write8 = _mappedM68kUnused8W;
                    memory_map[i].write16 = _mappedM68kUnused16W;
                    zbank_memory_map[i].read = _mappedZbankUnusedR;
                    zbank_memory_map[i].write = _mappedZbankUnusedW;
                }

                break;
            }

            case MceMemoryMapping.SubWordRam2MDirect:
            {
                for (int i = 8; i < 12; i++)
                {
                    sub_memory_map[i].read8 = null;
                    sub_memory_map[i].read16 = null;
                    sub_memory_map[i].write8 = null;
                    sub_memory_map[i].write16 = null;
                }

                break;
            }

            case MceMemoryMapping.MainWordRam2MDirect:
            {
                for (int i = cd_boot + 32; i < cd_boot + 36; i++)
                {
                    memory_map[i].read8 = null;
                    memory_map[i].read16 = null;
                    memory_map[i].write8 = null;
                    memory_map[i].write16 = null;
                    zbank_memory_map[i].read = null;
                    zbank_memory_map[i].write = null;
                }

                break;
            }

            case MceMemoryMapping.SubWordRamWait:
            {
                for (int i = 8; i < 12; i++)
                {
                    sub_memory_map[i].read8 = _mappedS68kLockupR8;
                    sub_memory_map[i].read16 = _mappedS68kLockupR16;
                    sub_memory_map[i].write8 = _mappedS68kLockupW8;
                    sub_memory_map[i].write16 = _mappedS68kLockupW16;
                }

                break;
            }

            case MceMemoryMapping.MainWordRam1MDirect:
            {
                for (int i = cd_boot + 32; i < cd_boot + 34; i++)
                {
                    memory_map[i].read8 = null;
                    memory_map[i].read16 = null;
                    memory_map[i].write8 = null;
                    memory_map[i].write16 = null;
                    zbank_memory_map[i].read = null;
                    zbank_memory_map[i].write = null;
                }

                break;
            }

            case MceMemoryMapping.SubWordRam1MDirect:
            {
                for (int i = 12; i < 14; i++)
                {
                    sub_memory_map[i].read8 = null;
                    sub_memory_map[i].read16 = null;
                    sub_memory_map[i].write8 = null;
                    sub_memory_map[i].write16 = null;
                }

                break;
            }

            case MceMemoryMapping.MainWordRam2MAddress:
            {
                for (int i = cd_boot + 32; i < cd_boot + 34; i++)
                {
                    memory_map[i].@base = new ArrayPointer<byte>(word_ram_2M) + ((i & 3) << 16);
                }

                break;
            }

            case MceMemoryMapping.SubWordRamOpenBus:
            {
                for (int i = 12; i < 14; i++)
                {
                    sub_memory_map[i].read8 = _mappedS68kReadBus8;
                    sub_memory_map[i].read16 = _mappedS68kReadBus16;
                    sub_memory_map[i].write8 = _mappedS68kUnused8W;
                    sub_memory_map[i].write16 = _mappedS68kUnused16W;
                }

                break;
            }
        }
    }
}
