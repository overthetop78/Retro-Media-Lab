using static RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed partial class Arm7Di
{
    private void DispatchSingleImmediatePreIndexed(int opcode_hash, uint opcode, Span<Arm7RegisterPair> registers, ref int clockTicks)
    {
        unchecked
        {
            switch (opcode_hash)
            {
                    case 0x500:
                    case 0x501:
                    case 0x502:
                    case 0x503:
                    case 0x504:
                    case 0x505:
                    case 0x506:
                    case 0x507:
                    case 0x508:
                    case 0x509:
                    case 0x50a:
                    case 0x50b:
                    case 0x50c:
                    case 0x50d:
                    case 0x50e:
                    case 0x50f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        CPUWriteMemory(address, dest == (int)RN_PC
                            ? unchecked(registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes)
                            : registers[dest].I);
                        clockTicks += 2 + MemoryAccessCycles;
                    }
                    break;

                    case 0x520:
                    case 0x521:
                    case 0x522:
                    case 0x523:
                    case 0x524:
                    case 0x525:
                    case 0x526:
                    case 0x527:
                    case 0x528:
                    case 0x529:
                    case 0x52a:
                    case 0x52b:
                    case 0x52c:
                    case 0x52d:
                    case 0x52e:
                    case 0x52f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(baseRegister)].I = (uint)(address);
                        CPUWriteMemory(address, dest == (int)RN_PC
                            ? unchecked(registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes)
                            : registers[dest].I);
                        clockTicks += 2 + MemoryAccessCycles;
                    }
                    break;

                    case 0x580:
                    case 0x581:
                    case 0x582:
                    case 0x583:
                    case 0x584:
                    case 0x585:
                    case 0x586:
                    case 0x587:
                    case 0x588:
                    case 0x589:
                    case 0x58a:
                    case 0x58b:
                    case 0x58c:
                    case 0x58d:
                    case 0x58e:
                    case 0x58f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        CPUWriteMemory(address, dest == (int)RN_PC
                            ? unchecked(registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes)
                            : registers[dest].I);
                        clockTicks += 2 + MemoryAccessCycles;
                    }
                    break;

                    case 0x5a0:
                    case 0x5a1:
                    case 0x5a2:
                    case 0x5a3:
                    case 0x5a4:
                    case 0x5a5:
                    case 0x5a6:
                    case 0x5a7:
                    case 0x5a8:
                    case 0x5a9:
                    case 0x5aa:
                    case 0x5ab:
                    case 0x5ac:
                    case 0x5ad:
                    case 0x5ae:
                    case 0x5af:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(baseRegister)].I = (uint)(address);
                        CPUWriteMemory(address, dest == (int)RN_PC
                            ? unchecked(registers[(int)RN_PC].I + (uint)CompilationConstants.InstructionBytes)
                            : registers[dest].I);
                        clockTicks += 2 + MemoryAccessCycles;
                    }
                    break;

                    case 0x510:
                    case 0x511:
                    case 0x512:
                    case 0x513:
                    case 0x514:
                    case 0x515:
                    case 0x516:
                    case 0x517:
                    case 0x518:
                    case 0x519:
                    case 0x51a:
                    case 0x51b:
                    case 0x51c:
                    case 0x51d:
                    case 0x51e:
                    case 0x51f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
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

                    case 0x530:
                    case 0x531:
                    case 0x532:
                    case 0x533:
                    case 0x534:
                    case 0x535:
                    case 0x536:
                    case 0x537:
                    case 0x538:
                    case 0x539:
                    case 0x53a:
                    case 0x53b:
                    case 0x53c:
                    case 0x53d:
                    case 0x53e:
                    case 0x53f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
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

                    case 0x590:
                    case 0x591:
                    case 0x592:
                    case 0x593:
                    case 0x594:
                    case 0x595:
                    case 0x596:
                    case 0x597:
                    case 0x598:
                    case 0x599:
                    case 0x59a:
                    case 0x59b:
                    case 0x59c:
                    case 0x59d:
                    case 0x59e:
                    case 0x59f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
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

                    case 0x5b0:
                    case 0x5b1:
                    case 0x5b2:
                    case 0x5b3:
                    case 0x5b4:
                    case 0x5b5:
                    case 0x5b6:
                    case 0x5b7:
                    case 0x5b8:
                    case 0x5b9:
                    case 0x5ba:
                    case 0x5bb:
                    case 0x5bc:
                    case 0x5bd:
                    case 0x5be:
                    case 0x5bf:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(dest)].I = (uint)(CPUReadMemory(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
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

                    case 0x540:
                    case 0x541:
                    case 0x542:
                    case 0x543:
                    case 0x544:
                    case 0x545:
                    case 0x546:
                    case 0x547:
                    case 0x548:
                    case 0x549:
                    case 0x54a:
                    case 0x54b:
                    case 0x54c:
                    case 0x54d:
                    case 0x54e:
                    case 0x54f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        clockTicks += 2 + MemoryAccessCycles;
                    }
                    break;

                    case 0x560:
                    case 0x561:
                    case 0x562:
                    case 0x563:
                    case 0x564:
                    case 0x565:
                    case 0x566:
                    case 0x567:
                    case 0x568:
                    case 0x569:
                    case 0x56a:
                    case 0x56b:
                    case 0x56c:
                    case 0x56d:
                    case 0x56e:
                    case 0x56f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(baseRegister)].I = (uint)(address);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        clockTicks += 2 + MemoryAccessCycles;
                    }
                    break;

                    case 0x5c0:
                    case 0x5c1:
                    case 0x5c2:
                    case 0x5c3:
                    case 0x5c4:
                    case 0x5c5:
                    case 0x5c6:
                    case 0x5c7:
                    case 0x5c8:
                    case 0x5c9:
                    case 0x5ca:
                    case 0x5cb:
                    case 0x5cc:
                    case 0x5cd:
                    case 0x5ce:
                    case 0x5cf:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        CPUWriteByte(address, registers[(int)(dest)].B.B0);
                        clockTicks += 2 + MemoryAccessCycles;
                    }
                    break;

                    case 0x5e0:
                    case 0x5e1:
                    case 0x5e2:
                    case 0x5e3:
                    case 0x5e4:
                    case 0x5e5:
                    case 0x5e6:
                    case 0x5e7:
                    case 0x5e8:
                    case 0x5e9:
                    case 0x5ea:
                    case 0x5eb:
                    case 0x5ec:
                    case 0x5ed:
                    case 0x5ee:
                    case 0x5ef:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(baseRegister)].I = (uint)(address);
                        CPUWriteByte(address, (byte)registers[(int)(dest)].I);
                        clockTicks += 2 + MemoryAccessCycles;
                    }
                    break;

                    case 0x550:
                    case 0x551:
                    case 0x552:
                    case 0x553:
                    case 0x554:
                    case 0x555:
                    case 0x556:
                    case 0x557:
                    case 0x558:
                    case 0x559:
                    case 0x55a:
                    case 0x55b:
                    case 0x55c:
                    case 0x55d:
                    case 0x55e:
                    case 0x55f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        clockTicks += MemoryLoadCycles;
                    }
                    break;

                    case 0x570:
                    case 0x571:
                    case 0x572:
                    case 0x573:
                    case 0x574:
                    case 0x575:
                    case 0x576:
                    case 0x577:
                    case 0x578:
                    case 0x579:
                    case 0x57a:
                    case 0x57b:
                    case 0x57c:
                    case 0x57d:
                    case 0x57e:
                    case 0x57f:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I - offset);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
                        clockTicks += MemoryLoadCycles;
                    }
                    break;

                    case 0x5d0:
                    case 0x5d1:
                    case 0x5d2:
                    case 0x5d3:
                    case 0x5d4:
                    case 0x5d5:
                    case 0x5d6:
                    case 0x5d7:
                    case 0x5d8:
                    case 0x5d9:
                    case 0x5da:
                    case 0x5db:
                    case 0x5dc:
                    case 0x5dd:
                    case 0x5de:
                    case 0x5df:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        clockTicks += MemoryLoadCycles;
                    }
                    break;

                    case 0x5f0:
                    case 0x5f1:
                    case 0x5f2:
                    case 0x5f3:
                    case 0x5f4:
                    case 0x5f5:
                    case 0x5f6:
                    case 0x5f7:
                    case 0x5f8:
                    case 0x5f9:
                    case 0x5fa:
                    case 0x5fb:
                    case 0x5fc:
                    case 0x5fd:
                    case 0x5fe:
                    case 0x5ff:
                    {

                        int offset = (int)(opcode & 0xFFF);
                        int dest = (int)((opcode >> 12) & 15);
                        int baseRegister = (int)((opcode >> 16) & 15);
                        uint address = (uint)(registers[(int)(baseRegister)].I + offset);
                        registers[(int)(dest)].I = (uint)(CPUReadByte(address));
                        if (dest != baseRegister)
                        registers[(int)(baseRegister)].I = (uint)(address);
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
