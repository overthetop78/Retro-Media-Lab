using static RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed partial class Arm7Di
{
    private void DispatchSingleImmediatePostIndexed(int opcode_hash, uint opcode, Span<Arm7RegisterPair> registers, ref int clockTicks)
    {
        unchecked
        {
            switch (opcode_hash)
            {
                    case 0x400:
                    case 0x401:
                    case 0x402:
                    case 0x403:
                    case 0x404:
                    case 0x405:
                    case 0x406:
                    case 0x407:
                    case 0x408:
                    case 0x409:
                    case 0x40a:
                    case 0x40b:
                    case 0x40c:
                    case 0x40d:
                    case 0x40e:
                    case 0x40f:

                    case 0x420:
                    case 0x421:
                    case 0x422:
                    case 0x423:
                    case 0x424:
                    case 0x425:
                    case 0x426:
                    case 0x427:
                    case 0x428:
                    case 0x429:
                    case 0x42a:
                    case 0x42b:
                    case 0x42c:
                    case 0x42d:
                    case 0x42e:
                    case 0x42f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        CPUWriteMemory(address, dest == (int)RN_PC
                            ? unchecked(registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes)
                            : registers[dest].I);
                        registers[(int)(baseRegister)].I = (uint)(address - offset);
                        clockTicks += 2 + MemoryAccessCycles;
                    }
                    break;

                    case 0x480:
                    case 0x481:
                    case 0x482:
                    case 0x483:
                    case 0x484:
                    case 0x485:
                    case 0x486:
                    case 0x487:
                    case 0x488:
                    case 0x489:
                    case 0x48a:
                    case 0x48b:
                    case 0x48c:
                    case 0x48d:
                    case 0x48e:
                    case 0x48f:

                    case 0x4a0:
                    case 0x4a1:
                    case 0x4a2:
                    case 0x4a3:
                    case 0x4a4:
                    case 0x4a5:
                    case 0x4a6:
                    case 0x4a7:
                    case 0x4a8:
                    case 0x4a9:
                    case 0x4aa:
                    case 0x4ab:
                    case 0x4ac:
                    case 0x4ad:
                    case 0x4ae:
                    case 0x4af:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        CPUWriteMemory(address, dest == (int)RN_PC
                            ? unchecked(registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes)
                            : registers[dest].I);
                        registers[(int)(baseRegister)].I = (uint)(address + offset);
                        clockTicks += 2 + MemoryAccessCycles;
                    }
                    break;

                    case 0x410:
                    case 0x411:
                    case 0x412:
                    case 0x413:
                    case 0x414:
                    case 0x415:
                    case 0x416:
                    case 0x417:
                    case 0x418:
                    case 0x419:
                    case 0x41a:
                    case 0x41b:
                    case 0x41c:
                    case 0x41d:
                    case 0x41e:
                    case 0x41f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I -= (uint)(offset);
                        clockTicks += MemoryLoadCycles;
                        if (dest == (int)RN_PC)
                        {
                            clockTicks += 2;
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        }
                    }
                    break;

                    case 0x430:
                    case 0x431:
                    case 0x432:
                    case 0x433:
                    case 0x434:
                    case 0x435:
                    case 0x436:
                    case 0x437:
                    case 0x438:
                    case 0x439:
                    case 0x43a:
                    case 0x43b:
                    case 0x43c:
                    case 0x43d:
                    case 0x43e:
                    case 0x43f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I -= (uint)(offset);
                        clockTicks += MemoryLoadCycles;
                        if (dest == (int)RN_PC)
                        {
                            clockTicks += 2;
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = registers[(int)RN_PC].I;
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        }
                    }
                    break;

                    case 0x490:
                    case 0x491:
                    case 0x492:
                    case 0x493:
                    case 0x494:
                    case 0x495:
                    case 0x496:
                    case 0x497:
                    case 0x498:
                    case 0x499:
                    case 0x49a:
                    case 0x49b:
                    case 0x49c:
                    case 0x49d:
                    case 0x49e:
                    case 0x49f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I += (uint)(offset);
                        clockTicks += MemoryLoadCycles;
                        if (dest == (int)RN_PC)
                        {
                            clockTicks += 2;
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = (uint)(registers[(int)RN_PC].I);
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        }
                    }
                    break;

                    case 0x4b0:
                    case 0x4b1:
                    case 0x4b2:
                    case 0x4b3:
                    case 0x4b4:
                    case 0x4b5:
                    case 0x4b6:
                    case 0x4b7:
                    case 0x4b8:
                    case 0x4b9:
                    case 0x4ba:
                    case 0x4bb:
                    case 0x4bc:
                    case 0x4bd:
                    case 0x4be:
                    case 0x4bf:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I += (uint)(offset);
                        clockTicks += MemoryLoadCycles;
                        if (dest == (int)RN_PC)
                        {
                            clockTicks += 2;
                            registers[(int)RN_PC].I &= CompilationConstants.InstructionAddressMask;
                            ArmNextPC = registers[(int)RN_PC].I;
                            registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                        }
                    }
                    break;

                    case 0x440:
                    case 0x441:
                    case 0x442:
                    case 0x443:
                    case 0x444:
                    case 0x445:
                    case 0x446:
                    case 0x447:
                    case 0x448:
                    case 0x449:
                    case 0x44a:
                    case 0x44b:
                    case 0x44c:
                    case 0x44d:
                    case 0x44e:
                    case 0x44f:

                    case 0x460:
                    case 0x461:
                    case 0x462:
                    case 0x463:
                    case 0x464:
                    case 0x465:
                    case 0x466:
                    case 0x467:
                    case 0x468:
                    case 0x469:
                    case 0x46a:
                    case 0x46b:
                    case 0x46c:
                    case 0x46d:
                    case 0x46e:
                    case 0x46f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        registers[(int)(baseRegister)].I = (uint)(address - offset);
                        clockTicks += 2 + MemoryAccessCycles;
                    }
                    break;

                    case 0x4c0:
                    case 0x4c1:
                    case 0x4c2:
                    case 0x4c3:
                    case 0x4c4:
                    case 0x4c5:
                    case 0x4c6:
                    case 0x4c7:
                    case 0x4c8:
                    case 0x4c9:
                    case 0x4ca:
                    case 0x4cb:
                    case 0x4cc:
                    case 0x4cd:
                    case 0x4ce:
                    case 0x4cf:

                    case 0x4e0:
                    case 0x4e1:
                    case 0x4e2:
                    case 0x4e3:
                    case 0x4e4:
                    case 0x4e5:
                    case 0x4e6:
                    case 0x4e7:
                    case 0x4e8:
                    case 0x4e9:
                    case 0x4ea:
                    case 0x4eb:
                    case 0x4ec:
                    case 0x4ed:
                    case 0x4ee:
                    case 0x4ef:

                    {
                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        registers[(int)(baseRegister)].I = (uint)(address + offset);
                        clockTicks += 2 + MemoryAccessCycles;
                    }
                    break;

                    case 0x450:
                    case 0x451:
                    case 0x452:
                    case 0x453:
                    case 0x454:
                    case 0x455:
                    case 0x456:
                    case 0x457:
                    case 0x458:
                    case 0x459:
                    case 0x45a:
                    case 0x45b:
                    case 0x45c:
                    case 0x45d:
                    case 0x45e:
                    case 0x45f:

                    case 0x470:
                    case 0x471:
                    case 0x472:
                    case 0x473:
                    case 0x474:
                    case 0x475:
                    case 0x476:
                    case 0x477:
                    case 0x478:
                    case 0x479:
                    case 0x47a:
                    case 0x47b:
                    case 0x47c:
                    case 0x47d:
                    case 0x47e:
                    case 0x47f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I -= (uint)(offset);
                        clockTicks += MemoryLoadCycles;
                    }
                    break;

                    case 0x4d0:
                    case 0x4d1:
                    case 0x4d2:
                    case 0x4d3:
                    case 0x4d4:
                    case 0x4d5:
                    case 0x4d6:
                    case 0x4d7:
                    case 0x4d8:
                    case 0x4d9:
                    case 0x4da:
                    case 0x4db:
                    case 0x4dc:
                    case 0x4dd:
                    case 0x4de:
                    case 0x4df:

                    case 0x4f0:
                    case 0x4f1:
                    case 0x4f2:
                    case 0x4f3:
                    case 0x4f4:
                    case 0x4f5:
                    case 0x4f6:
                    case 0x4f7:
                    case 0x4f8:
                    case 0x4f9:
                    case 0x4fa:
                    case 0x4fb:
                    case 0x4fc:
                    case 0x4fd:
                    case 0x4fe:
                    case 0x4ff:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I += (uint)(offset);
                        clockTicks += MemoryLoadCycles;
                    }
                    break;

                    default:
                        CPUUndefinedException();
                        break;
            }
        }
    }
}
