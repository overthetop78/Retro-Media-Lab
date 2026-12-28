namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

internal static class M68000InstructionMetadata
{
    internal enum Operation : byte
    {
        Ori, Illegal, Btst, Movep, Bchg, Bclr, Bset, Andi, Subi, Addi,
        Eori, Cmpi, Move, Movea, Negx, Chk, Lea, Clr, Neg, Not,
        Nbcd, Swap, Pea, Ext, Movem, Tst, Tas, Trap, Link, Unlk,
        Reset, Nop, Stop, Rte, Rts, Trapv, Rtr, Jsr, Jmp, Addq,
        St, Dbt, Subq, Sf, Dbf, Shi, Dbhi, Sls, Dbls, Scc,
        Dbcc, Scs, Dbcs, Sne, Dbne, Seq, Dbeq, Svc, Dbvc, Svs,
        Dbvs, Spl, Dbpl, Smi, Dbmi, Sge, Dbge, Slt, Dblt, Sgt,
        Dbgt, Sle, Dble, Bra, Bsr, Bhi, Bls, Bcc, Bcs, Bne,
        Beq, Bvc, Bvs, Bpl, Bmi, Bge, Blt, Bgt, Ble, Moveq,
        Or, Divu, Sbcd, Divs, Sub, Suba, Subx, LineA, Cmp, Cmpa,
        Eor, Cmpm, And, Mulu, Abcd, Exg, Muls, Add, Adda, Addx,
        Asr, Lsr, Roxr, Ror, Asl, Lsl, Roxl, Rol, LineF,
    }
    internal enum Form : byte
    {
        None,
        D, Ai, Pi, Pi7, Pd, Pd7, Di, Ix, Aw, Al,
        Toc, Tos, R, Er, Pcdi, Pcix, I, Re, S, A,
        Frs, A7, Tou, Fru, Rr, Mm, Ay7, Ax7, Axy7, Dd,
        Aa, Da,
    }
    internal readonly record struct Descriptor(Operation Operation, byte HandlerWidth,
        Form First = Form.None, Form Second = Form.None, Form Third = Form.None);

    private static readonly Descriptor[] Handlers =
    [
        new(Operation.Ori, 8, Form.D), // 0: m68k_op_ori_8_d
        new(Operation.Illegal, 0), // 1: m68k_op_illegal
        new(Operation.Ori, 8, Form.Ai), // 2: m68k_op_ori_8_ai
        new(Operation.Ori, 8, Form.Pi), // 3: m68k_op_ori_8_pi
        new(Operation.Ori, 8, Form.Pi7), // 4: m68k_op_ori_8_pi7
        new(Operation.Ori, 8, Form.Pd), // 5: m68k_op_ori_8_pd
        new(Operation.Ori, 8, Form.Pd7), // 6: m68k_op_ori_8_pd7
        new(Operation.Ori, 8, Form.Di), // 7: m68k_op_ori_8_di
        new(Operation.Ori, 8, Form.Ix), // 8: m68k_op_ori_8_ix
        new(Operation.Ori, 8, Form.Aw), // 9: m68k_op_ori_8_aw
        new(Operation.Ori, 8, Form.Al), // 10: m68k_op_ori_8_al
        new(Operation.Ori, 16, Form.Toc), // 11: m68k_op_ori_16_toc
        new(Operation.Ori, 16, Form.D), // 12: m68k_op_ori_16_d
        new(Operation.Ori, 16, Form.Ai), // 13: m68k_op_ori_16_ai
        new(Operation.Ori, 16, Form.Pi), // 14: m68k_op_ori_16_pi
        new(Operation.Ori, 16, Form.Pd), // 15: m68k_op_ori_16_pd
        new(Operation.Ori, 16, Form.Di), // 16: m68k_op_ori_16_di
        new(Operation.Ori, 16, Form.Ix), // 17: m68k_op_ori_16_ix
        new(Operation.Ori, 16, Form.Aw), // 18: m68k_op_ori_16_aw
        new(Operation.Ori, 16, Form.Al), // 19: m68k_op_ori_16_al
        new(Operation.Ori, 16, Form.Tos), // 20: m68k_op_ori_16_tos
        new(Operation.Ori, 32, Form.D), // 21: m68k_op_ori_32_d
        new(Operation.Ori, 32, Form.Ai), // 22: m68k_op_ori_32_ai
        new(Operation.Ori, 32, Form.Pi), // 23: m68k_op_ori_32_pi
        new(Operation.Ori, 32, Form.Pd), // 24: m68k_op_ori_32_pd
        new(Operation.Ori, 32, Form.Di), // 25: m68k_op_ori_32_di
        new(Operation.Ori, 32, Form.Ix), // 26: m68k_op_ori_32_ix
        new(Operation.Ori, 32, Form.Aw), // 27: m68k_op_ori_32_aw
        new(Operation.Ori, 32, Form.Al), // 28: m68k_op_ori_32_al
        new(Operation.Btst, 32, Form.R, Form.D), // 29: m68k_op_btst_32_r_d
        new(Operation.Movep, 16, Form.Er), // 30: m68k_op_movep_16_er
        new(Operation.Btst, 8, Form.R, Form.Ai), // 31: m68k_op_btst_8_r_ai
        new(Operation.Btst, 8, Form.R, Form.Pi), // 32: m68k_op_btst_8_r_pi
        new(Operation.Btst, 8, Form.R, Form.Pi7), // 33: m68k_op_btst_8_r_pi7
        new(Operation.Btst, 8, Form.R, Form.Pd), // 34: m68k_op_btst_8_r_pd
        new(Operation.Btst, 8, Form.R, Form.Pd7), // 35: m68k_op_btst_8_r_pd7
        new(Operation.Btst, 8, Form.R, Form.Di), // 36: m68k_op_btst_8_r_di
        new(Operation.Btst, 8, Form.R, Form.Ix), // 37: m68k_op_btst_8_r_ix
        new(Operation.Btst, 8, Form.R, Form.Aw), // 38: m68k_op_btst_8_r_aw
        new(Operation.Btst, 8, Form.R, Form.Al), // 39: m68k_op_btst_8_r_al
        new(Operation.Btst, 8, Form.R, Form.Pcdi), // 40: m68k_op_btst_8_r_pcdi
        new(Operation.Btst, 8, Form.R, Form.Pcix), // 41: m68k_op_btst_8_r_pcix
        new(Operation.Btst, 8, Form.R, Form.I), // 42: m68k_op_btst_8_r_i
        new(Operation.Bchg, 32, Form.R, Form.D), // 43: m68k_op_bchg_32_r_d
        new(Operation.Movep, 32, Form.Er), // 44: m68k_op_movep_32_er
        new(Operation.Bchg, 8, Form.R, Form.Ai), // 45: m68k_op_bchg_8_r_ai
        new(Operation.Bchg, 8, Form.R, Form.Pi), // 46: m68k_op_bchg_8_r_pi
        new(Operation.Bchg, 8, Form.R, Form.Pi7), // 47: m68k_op_bchg_8_r_pi7
        new(Operation.Bchg, 8, Form.R, Form.Pd), // 48: m68k_op_bchg_8_r_pd
        new(Operation.Bchg, 8, Form.R, Form.Pd7), // 49: m68k_op_bchg_8_r_pd7
        new(Operation.Bchg, 8, Form.R, Form.Di), // 50: m68k_op_bchg_8_r_di
        new(Operation.Bchg, 8, Form.R, Form.Ix), // 51: m68k_op_bchg_8_r_ix
        new(Operation.Bchg, 8, Form.R, Form.Aw), // 52: m68k_op_bchg_8_r_aw
        new(Operation.Bchg, 8, Form.R, Form.Al), // 53: m68k_op_bchg_8_r_al
        new(Operation.Bclr, 32, Form.R, Form.D), // 54: m68k_op_bclr_32_r_d
        new(Operation.Movep, 16, Form.Re), // 55: m68k_op_movep_16_re
        new(Operation.Bclr, 8, Form.R, Form.Ai), // 56: m68k_op_bclr_8_r_ai
        new(Operation.Bclr, 8, Form.R, Form.Pi), // 57: m68k_op_bclr_8_r_pi
        new(Operation.Bclr, 8, Form.R, Form.Pi7), // 58: m68k_op_bclr_8_r_pi7
        new(Operation.Bclr, 8, Form.R, Form.Pd), // 59: m68k_op_bclr_8_r_pd
        new(Operation.Bclr, 8, Form.R, Form.Pd7), // 60: m68k_op_bclr_8_r_pd7
        new(Operation.Bclr, 8, Form.R, Form.Di), // 61: m68k_op_bclr_8_r_di
        new(Operation.Bclr, 8, Form.R, Form.Ix), // 62: m68k_op_bclr_8_r_ix
        new(Operation.Bclr, 8, Form.R, Form.Aw), // 63: m68k_op_bclr_8_r_aw
        new(Operation.Bclr, 8, Form.R, Form.Al), // 64: m68k_op_bclr_8_r_al
        new(Operation.Bset, 32, Form.R, Form.D), // 65: m68k_op_bset_32_r_d
        new(Operation.Movep, 32, Form.Re), // 66: m68k_op_movep_32_re
        new(Operation.Bset, 8, Form.R, Form.Ai), // 67: m68k_op_bset_8_r_ai
        new(Operation.Bset, 8, Form.R, Form.Pi), // 68: m68k_op_bset_8_r_pi
        new(Operation.Bset, 8, Form.R, Form.Pi7), // 69: m68k_op_bset_8_r_pi7
        new(Operation.Bset, 8, Form.R, Form.Pd), // 70: m68k_op_bset_8_r_pd
        new(Operation.Bset, 8, Form.R, Form.Pd7), // 71: m68k_op_bset_8_r_pd7
        new(Operation.Bset, 8, Form.R, Form.Di), // 72: m68k_op_bset_8_r_di
        new(Operation.Bset, 8, Form.R, Form.Ix), // 73: m68k_op_bset_8_r_ix
        new(Operation.Bset, 8, Form.R, Form.Aw), // 74: m68k_op_bset_8_r_aw
        new(Operation.Bset, 8, Form.R, Form.Al), // 75: m68k_op_bset_8_r_al
        new(Operation.Andi, 8, Form.D), // 76: m68k_op_andi_8_d
        new(Operation.Andi, 8, Form.Ai), // 77: m68k_op_andi_8_ai
        new(Operation.Andi, 8, Form.Pi), // 78: m68k_op_andi_8_pi
        new(Operation.Andi, 8, Form.Pi7), // 79: m68k_op_andi_8_pi7
        new(Operation.Andi, 8, Form.Pd), // 80: m68k_op_andi_8_pd
        new(Operation.Andi, 8, Form.Pd7), // 81: m68k_op_andi_8_pd7
        new(Operation.Andi, 8, Form.Di), // 82: m68k_op_andi_8_di
        new(Operation.Andi, 8, Form.Ix), // 83: m68k_op_andi_8_ix
        new(Operation.Andi, 8, Form.Aw), // 84: m68k_op_andi_8_aw
        new(Operation.Andi, 8, Form.Al), // 85: m68k_op_andi_8_al
        new(Operation.Andi, 16, Form.Toc), // 86: m68k_op_andi_16_toc
        new(Operation.Andi, 16, Form.D), // 87: m68k_op_andi_16_d
        new(Operation.Andi, 16, Form.Ai), // 88: m68k_op_andi_16_ai
        new(Operation.Andi, 16, Form.Pi), // 89: m68k_op_andi_16_pi
        new(Operation.Andi, 16, Form.Pd), // 90: m68k_op_andi_16_pd
        new(Operation.Andi, 16, Form.Di), // 91: m68k_op_andi_16_di
        new(Operation.Andi, 16, Form.Ix), // 92: m68k_op_andi_16_ix
        new(Operation.Andi, 16, Form.Aw), // 93: m68k_op_andi_16_aw
        new(Operation.Andi, 16, Form.Al), // 94: m68k_op_andi_16_al
        new(Operation.Andi, 16, Form.Tos), // 95: m68k_op_andi_16_tos
        new(Operation.Andi, 32, Form.D), // 96: m68k_op_andi_32_d
        new(Operation.Andi, 32, Form.Ai), // 97: m68k_op_andi_32_ai
        new(Operation.Andi, 32, Form.Pi), // 98: m68k_op_andi_32_pi
        new(Operation.Andi, 32, Form.Pd), // 99: m68k_op_andi_32_pd
        new(Operation.Andi, 32, Form.Di), // 100: m68k_op_andi_32_di
        new(Operation.Andi, 32, Form.Ix), // 101: m68k_op_andi_32_ix
        new(Operation.Andi, 32, Form.Aw), // 102: m68k_op_andi_32_aw
        new(Operation.Andi, 32, Form.Al), // 103: m68k_op_andi_32_al
        new(Operation.Subi, 8, Form.D), // 104: m68k_op_subi_8_d
        new(Operation.Subi, 8, Form.Ai), // 105: m68k_op_subi_8_ai
        new(Operation.Subi, 8, Form.Pi), // 106: m68k_op_subi_8_pi
        new(Operation.Subi, 8, Form.Pi7), // 107: m68k_op_subi_8_pi7
        new(Operation.Subi, 8, Form.Pd), // 108: m68k_op_subi_8_pd
        new(Operation.Subi, 8, Form.Pd7), // 109: m68k_op_subi_8_pd7
        new(Operation.Subi, 8, Form.Di), // 110: m68k_op_subi_8_di
        new(Operation.Subi, 8, Form.Ix), // 111: m68k_op_subi_8_ix
        new(Operation.Subi, 8, Form.Aw), // 112: m68k_op_subi_8_aw
        new(Operation.Subi, 8, Form.Al), // 113: m68k_op_subi_8_al
        new(Operation.Subi, 16, Form.D), // 114: m68k_op_subi_16_d
        new(Operation.Subi, 16, Form.Ai), // 115: m68k_op_subi_16_ai
        new(Operation.Subi, 16, Form.Pi), // 116: m68k_op_subi_16_pi
        new(Operation.Subi, 16, Form.Pd), // 117: m68k_op_subi_16_pd
        new(Operation.Subi, 16, Form.Di), // 118: m68k_op_subi_16_di
        new(Operation.Subi, 16, Form.Ix), // 119: m68k_op_subi_16_ix
        new(Operation.Subi, 16, Form.Aw), // 120: m68k_op_subi_16_aw
        new(Operation.Subi, 16, Form.Al), // 121: m68k_op_subi_16_al
        new(Operation.Subi, 32, Form.D), // 122: m68k_op_subi_32_d
        new(Operation.Subi, 32, Form.Ai), // 123: m68k_op_subi_32_ai
        new(Operation.Subi, 32, Form.Pi), // 124: m68k_op_subi_32_pi
        new(Operation.Subi, 32, Form.Pd), // 125: m68k_op_subi_32_pd
        new(Operation.Subi, 32, Form.Di), // 126: m68k_op_subi_32_di
        new(Operation.Subi, 32, Form.Ix), // 127: m68k_op_subi_32_ix
        new(Operation.Subi, 32, Form.Aw), // 128: m68k_op_subi_32_aw
        new(Operation.Subi, 32, Form.Al), // 129: m68k_op_subi_32_al
        new(Operation.Addi, 8, Form.D), // 130: m68k_op_addi_8_d
        new(Operation.Addi, 8, Form.Ai), // 131: m68k_op_addi_8_ai
        new(Operation.Addi, 8, Form.Pi), // 132: m68k_op_addi_8_pi
        new(Operation.Addi, 8, Form.Pi7), // 133: m68k_op_addi_8_pi7
        new(Operation.Addi, 8, Form.Pd), // 134: m68k_op_addi_8_pd
        new(Operation.Addi, 8, Form.Pd7), // 135: m68k_op_addi_8_pd7
        new(Operation.Addi, 8, Form.Di), // 136: m68k_op_addi_8_di
        new(Operation.Addi, 8, Form.Ix), // 137: m68k_op_addi_8_ix
        new(Operation.Addi, 8, Form.Aw), // 138: m68k_op_addi_8_aw
        new(Operation.Addi, 8, Form.Al), // 139: m68k_op_addi_8_al
        new(Operation.Addi, 16, Form.D), // 140: m68k_op_addi_16_d
        new(Operation.Addi, 16, Form.Ai), // 141: m68k_op_addi_16_ai
        new(Operation.Addi, 16, Form.Pi), // 142: m68k_op_addi_16_pi
        new(Operation.Addi, 16, Form.Pd), // 143: m68k_op_addi_16_pd
        new(Operation.Addi, 16, Form.Di), // 144: m68k_op_addi_16_di
        new(Operation.Addi, 16, Form.Ix), // 145: m68k_op_addi_16_ix
        new(Operation.Addi, 16, Form.Aw), // 146: m68k_op_addi_16_aw
        new(Operation.Addi, 16, Form.Al), // 147: m68k_op_addi_16_al
        new(Operation.Addi, 32, Form.D), // 148: m68k_op_addi_32_d
        new(Operation.Addi, 32, Form.Ai), // 149: m68k_op_addi_32_ai
        new(Operation.Addi, 32, Form.Pi), // 150: m68k_op_addi_32_pi
        new(Operation.Addi, 32, Form.Pd), // 151: m68k_op_addi_32_pd
        new(Operation.Addi, 32, Form.Di), // 152: m68k_op_addi_32_di
        new(Operation.Addi, 32, Form.Ix), // 153: m68k_op_addi_32_ix
        new(Operation.Addi, 32, Form.Aw), // 154: m68k_op_addi_32_aw
        new(Operation.Addi, 32, Form.Al), // 155: m68k_op_addi_32_al
        new(Operation.Btst, 32, Form.S, Form.D), // 156: m68k_op_btst_32_s_d
        new(Operation.Btst, 8, Form.S, Form.Ai), // 157: m68k_op_btst_8_s_ai
        new(Operation.Btst, 8, Form.S, Form.Pi), // 158: m68k_op_btst_8_s_pi
        new(Operation.Btst, 8, Form.S, Form.Pi7), // 159: m68k_op_btst_8_s_pi7
        new(Operation.Btst, 8, Form.S, Form.Pd), // 160: m68k_op_btst_8_s_pd
        new(Operation.Btst, 8, Form.S, Form.Pd7), // 161: m68k_op_btst_8_s_pd7
        new(Operation.Btst, 8, Form.S, Form.Di), // 162: m68k_op_btst_8_s_di
        new(Operation.Btst, 8, Form.S, Form.Ix), // 163: m68k_op_btst_8_s_ix
        new(Operation.Btst, 8, Form.S, Form.Aw), // 164: m68k_op_btst_8_s_aw
        new(Operation.Btst, 8, Form.S, Form.Al), // 165: m68k_op_btst_8_s_al
        new(Operation.Btst, 8, Form.S, Form.Pcdi), // 166: m68k_op_btst_8_s_pcdi
        new(Operation.Btst, 8, Form.S, Form.Pcix), // 167: m68k_op_btst_8_s_pcix
        new(Operation.Bchg, 32, Form.S, Form.D), // 168: m68k_op_bchg_32_s_d
        new(Operation.Bchg, 8, Form.S, Form.Ai), // 169: m68k_op_bchg_8_s_ai
        new(Operation.Bchg, 8, Form.S, Form.Pi), // 170: m68k_op_bchg_8_s_pi
        new(Operation.Bchg, 8, Form.S, Form.Pi7), // 171: m68k_op_bchg_8_s_pi7
        new(Operation.Bchg, 8, Form.S, Form.Pd), // 172: m68k_op_bchg_8_s_pd
        new(Operation.Bchg, 8, Form.S, Form.Pd7), // 173: m68k_op_bchg_8_s_pd7
        new(Operation.Bchg, 8, Form.S, Form.Di), // 174: m68k_op_bchg_8_s_di
        new(Operation.Bchg, 8, Form.S, Form.Ix), // 175: m68k_op_bchg_8_s_ix
        new(Operation.Bchg, 8, Form.S, Form.Aw), // 176: m68k_op_bchg_8_s_aw
        new(Operation.Bchg, 8, Form.S, Form.Al), // 177: m68k_op_bchg_8_s_al
        new(Operation.Bclr, 32, Form.S, Form.D), // 178: m68k_op_bclr_32_s_d
        new(Operation.Bclr, 8, Form.S, Form.Ai), // 179: m68k_op_bclr_8_s_ai
        new(Operation.Bclr, 8, Form.S, Form.Pi), // 180: m68k_op_bclr_8_s_pi
        new(Operation.Bclr, 8, Form.S, Form.Pi7), // 181: m68k_op_bclr_8_s_pi7
        new(Operation.Bclr, 8, Form.S, Form.Pd), // 182: m68k_op_bclr_8_s_pd
        new(Operation.Bclr, 8, Form.S, Form.Pd7), // 183: m68k_op_bclr_8_s_pd7
        new(Operation.Bclr, 8, Form.S, Form.Di), // 184: m68k_op_bclr_8_s_di
        new(Operation.Bclr, 8, Form.S, Form.Ix), // 185: m68k_op_bclr_8_s_ix
        new(Operation.Bclr, 8, Form.S, Form.Aw), // 186: m68k_op_bclr_8_s_aw
        new(Operation.Bclr, 8, Form.S, Form.Al), // 187: m68k_op_bclr_8_s_al
        new(Operation.Bset, 32, Form.S, Form.D), // 188: m68k_op_bset_32_s_d
        new(Operation.Bset, 8, Form.S, Form.Ai), // 189: m68k_op_bset_8_s_ai
        new(Operation.Bset, 8, Form.S, Form.Pi), // 190: m68k_op_bset_8_s_pi
        new(Operation.Bset, 8, Form.S, Form.Pi7), // 191: m68k_op_bset_8_s_pi7
        new(Operation.Bset, 8, Form.S, Form.Pd), // 192: m68k_op_bset_8_s_pd
        new(Operation.Bset, 8, Form.S, Form.Pd7), // 193: m68k_op_bset_8_s_pd7
        new(Operation.Bset, 8, Form.S, Form.Di), // 194: m68k_op_bset_8_s_di
        new(Operation.Bset, 8, Form.S, Form.Ix), // 195: m68k_op_bset_8_s_ix
        new(Operation.Bset, 8, Form.S, Form.Aw), // 196: m68k_op_bset_8_s_aw
        new(Operation.Bset, 8, Form.S, Form.Al), // 197: m68k_op_bset_8_s_al
        new(Operation.Eori, 8, Form.D), // 198: m68k_op_eori_8_d
        new(Operation.Eori, 8, Form.Ai), // 199: m68k_op_eori_8_ai
        new(Operation.Eori, 8, Form.Pi), // 200: m68k_op_eori_8_pi
        new(Operation.Eori, 8, Form.Pi7), // 201: m68k_op_eori_8_pi7
        new(Operation.Eori, 8, Form.Pd), // 202: m68k_op_eori_8_pd
        new(Operation.Eori, 8, Form.Pd7), // 203: m68k_op_eori_8_pd7
        new(Operation.Eori, 8, Form.Di), // 204: m68k_op_eori_8_di
        new(Operation.Eori, 8, Form.Ix), // 205: m68k_op_eori_8_ix
        new(Operation.Eori, 8, Form.Aw), // 206: m68k_op_eori_8_aw
        new(Operation.Eori, 8, Form.Al), // 207: m68k_op_eori_8_al
        new(Operation.Eori, 16, Form.Toc), // 208: m68k_op_eori_16_toc
        new(Operation.Eori, 16, Form.D), // 209: m68k_op_eori_16_d
        new(Operation.Eori, 16, Form.Ai), // 210: m68k_op_eori_16_ai
        new(Operation.Eori, 16, Form.Pi), // 211: m68k_op_eori_16_pi
        new(Operation.Eori, 16, Form.Pd), // 212: m68k_op_eori_16_pd
        new(Operation.Eori, 16, Form.Di), // 213: m68k_op_eori_16_di
        new(Operation.Eori, 16, Form.Ix), // 214: m68k_op_eori_16_ix
        new(Operation.Eori, 16, Form.Aw), // 215: m68k_op_eori_16_aw
        new(Operation.Eori, 16, Form.Al), // 216: m68k_op_eori_16_al
        new(Operation.Eori, 16, Form.Tos), // 217: m68k_op_eori_16_tos
        new(Operation.Eori, 32, Form.D), // 218: m68k_op_eori_32_d
        new(Operation.Eori, 32, Form.Ai), // 219: m68k_op_eori_32_ai
        new(Operation.Eori, 32, Form.Pi), // 220: m68k_op_eori_32_pi
        new(Operation.Eori, 32, Form.Pd), // 221: m68k_op_eori_32_pd
        new(Operation.Eori, 32, Form.Di), // 222: m68k_op_eori_32_di
        new(Operation.Eori, 32, Form.Ix), // 223: m68k_op_eori_32_ix
        new(Operation.Eori, 32, Form.Aw), // 224: m68k_op_eori_32_aw
        new(Operation.Eori, 32, Form.Al), // 225: m68k_op_eori_32_al
        new(Operation.Cmpi, 8, Form.D), // 226: m68k_op_cmpi_8_d
        new(Operation.Cmpi, 8, Form.Ai), // 227: m68k_op_cmpi_8_ai
        new(Operation.Cmpi, 8, Form.Pi), // 228: m68k_op_cmpi_8_pi
        new(Operation.Cmpi, 8, Form.Pi7), // 229: m68k_op_cmpi_8_pi7
        new(Operation.Cmpi, 8, Form.Pd), // 230: m68k_op_cmpi_8_pd
        new(Operation.Cmpi, 8, Form.Pd7), // 231: m68k_op_cmpi_8_pd7
        new(Operation.Cmpi, 8, Form.Di), // 232: m68k_op_cmpi_8_di
        new(Operation.Cmpi, 8, Form.Ix), // 233: m68k_op_cmpi_8_ix
        new(Operation.Cmpi, 8, Form.Aw), // 234: m68k_op_cmpi_8_aw
        new(Operation.Cmpi, 8, Form.Al), // 235: m68k_op_cmpi_8_al
        new(Operation.Cmpi, 16, Form.D), // 236: m68k_op_cmpi_16_d
        new(Operation.Cmpi, 16, Form.Ai), // 237: m68k_op_cmpi_16_ai
        new(Operation.Cmpi, 16, Form.Pi), // 238: m68k_op_cmpi_16_pi
        new(Operation.Cmpi, 16, Form.Pd), // 239: m68k_op_cmpi_16_pd
        new(Operation.Cmpi, 16, Form.Di), // 240: m68k_op_cmpi_16_di
        new(Operation.Cmpi, 16, Form.Ix), // 241: m68k_op_cmpi_16_ix
        new(Operation.Cmpi, 16, Form.Aw), // 242: m68k_op_cmpi_16_aw
        new(Operation.Cmpi, 16, Form.Al), // 243: m68k_op_cmpi_16_al
        new(Operation.Cmpi, 32, Form.D), // 244: m68k_op_cmpi_32_d
        new(Operation.Cmpi, 32, Form.Ai), // 245: m68k_op_cmpi_32_ai
        new(Operation.Cmpi, 32, Form.Pi), // 246: m68k_op_cmpi_32_pi
        new(Operation.Cmpi, 32, Form.Pd), // 247: m68k_op_cmpi_32_pd
        new(Operation.Cmpi, 32, Form.Di), // 248: m68k_op_cmpi_32_di
        new(Operation.Cmpi, 32, Form.Ix), // 249: m68k_op_cmpi_32_ix
        new(Operation.Cmpi, 32, Form.Aw), // 250: m68k_op_cmpi_32_aw
        new(Operation.Cmpi, 32, Form.Al), // 251: m68k_op_cmpi_32_al
        new(Operation.Move, 8, Form.D, Form.D), // 252: m68k_op_move_8_d_d
        new(Operation.Move, 8, Form.D, Form.Ai), // 253: m68k_op_move_8_d_ai
        new(Operation.Move, 8, Form.D, Form.Pi), // 254: m68k_op_move_8_d_pi
        new(Operation.Move, 8, Form.D, Form.Pi7), // 255: m68k_op_move_8_d_pi7
        new(Operation.Move, 8, Form.D, Form.Pd), // 256: m68k_op_move_8_d_pd
        new(Operation.Move, 8, Form.D, Form.Pd7), // 257: m68k_op_move_8_d_pd7
        new(Operation.Move, 8, Form.D, Form.Di), // 258: m68k_op_move_8_d_di
        new(Operation.Move, 8, Form.D, Form.Ix), // 259: m68k_op_move_8_d_ix
        new(Operation.Move, 8, Form.D, Form.Aw), // 260: m68k_op_move_8_d_aw
        new(Operation.Move, 8, Form.D, Form.Al), // 261: m68k_op_move_8_d_al
        new(Operation.Move, 8, Form.D, Form.Pcdi), // 262: m68k_op_move_8_d_pcdi
        new(Operation.Move, 8, Form.D, Form.Pcix), // 263: m68k_op_move_8_d_pcix
        new(Operation.Move, 8, Form.D, Form.I), // 264: m68k_op_move_8_d_i
        new(Operation.Move, 8, Form.Ai, Form.D), // 265: m68k_op_move_8_ai_d
        new(Operation.Move, 8, Form.Ai, Form.Ai), // 266: m68k_op_move_8_ai_ai
        new(Operation.Move, 8, Form.Ai, Form.Pi), // 267: m68k_op_move_8_ai_pi
        new(Operation.Move, 8, Form.Ai, Form.Pi7), // 268: m68k_op_move_8_ai_pi7
        new(Operation.Move, 8, Form.Ai, Form.Pd), // 269: m68k_op_move_8_ai_pd
        new(Operation.Move, 8, Form.Ai, Form.Pd7), // 270: m68k_op_move_8_ai_pd7
        new(Operation.Move, 8, Form.Ai, Form.Di), // 271: m68k_op_move_8_ai_di
        new(Operation.Move, 8, Form.Ai, Form.Ix), // 272: m68k_op_move_8_ai_ix
        new(Operation.Move, 8, Form.Ai, Form.Aw), // 273: m68k_op_move_8_ai_aw
        new(Operation.Move, 8, Form.Ai, Form.Al), // 274: m68k_op_move_8_ai_al
        new(Operation.Move, 8, Form.Ai, Form.Pcdi), // 275: m68k_op_move_8_ai_pcdi
        new(Operation.Move, 8, Form.Ai, Form.Pcix), // 276: m68k_op_move_8_ai_pcix
        new(Operation.Move, 8, Form.Ai, Form.I), // 277: m68k_op_move_8_ai_i
        new(Operation.Move, 8, Form.Pi, Form.D), // 278: m68k_op_move_8_pi_d
        new(Operation.Move, 8, Form.Pi, Form.Ai), // 279: m68k_op_move_8_pi_ai
        new(Operation.Move, 8, Form.Pi, Form.Pi), // 280: m68k_op_move_8_pi_pi
        new(Operation.Move, 8, Form.Pi, Form.Pi7), // 281: m68k_op_move_8_pi_pi7
        new(Operation.Move, 8, Form.Pi, Form.Pd), // 282: m68k_op_move_8_pi_pd
        new(Operation.Move, 8, Form.Pi, Form.Pd7), // 283: m68k_op_move_8_pi_pd7
        new(Operation.Move, 8, Form.Pi, Form.Di), // 284: m68k_op_move_8_pi_di
        new(Operation.Move, 8, Form.Pi, Form.Ix), // 285: m68k_op_move_8_pi_ix
        new(Operation.Move, 8, Form.Pi, Form.Aw), // 286: m68k_op_move_8_pi_aw
        new(Operation.Move, 8, Form.Pi, Form.Al), // 287: m68k_op_move_8_pi_al
        new(Operation.Move, 8, Form.Pi, Form.Pcdi), // 288: m68k_op_move_8_pi_pcdi
        new(Operation.Move, 8, Form.Pi, Form.Pcix), // 289: m68k_op_move_8_pi_pcix
        new(Operation.Move, 8, Form.Pi, Form.I), // 290: m68k_op_move_8_pi_i
        new(Operation.Move, 8, Form.Pd, Form.D), // 291: m68k_op_move_8_pd_d
        new(Operation.Move, 8, Form.Pd, Form.Ai), // 292: m68k_op_move_8_pd_ai
        new(Operation.Move, 8, Form.Pd, Form.Pi), // 293: m68k_op_move_8_pd_pi
        new(Operation.Move, 8, Form.Pd, Form.Pi7), // 294: m68k_op_move_8_pd_pi7
        new(Operation.Move, 8, Form.Pd, Form.Pd), // 295: m68k_op_move_8_pd_pd
        new(Operation.Move, 8, Form.Pd, Form.Pd7), // 296: m68k_op_move_8_pd_pd7
        new(Operation.Move, 8, Form.Pd, Form.Di), // 297: m68k_op_move_8_pd_di
        new(Operation.Move, 8, Form.Pd, Form.Ix), // 298: m68k_op_move_8_pd_ix
        new(Operation.Move, 8, Form.Pd, Form.Aw), // 299: m68k_op_move_8_pd_aw
        new(Operation.Move, 8, Form.Pd, Form.Al), // 300: m68k_op_move_8_pd_al
        new(Operation.Move, 8, Form.Pd, Form.Pcdi), // 301: m68k_op_move_8_pd_pcdi
        new(Operation.Move, 8, Form.Pd, Form.Pcix), // 302: m68k_op_move_8_pd_pcix
        new(Operation.Move, 8, Form.Pd, Form.I), // 303: m68k_op_move_8_pd_i
        new(Operation.Move, 8, Form.Di, Form.D), // 304: m68k_op_move_8_di_d
        new(Operation.Move, 8, Form.Di, Form.Ai), // 305: m68k_op_move_8_di_ai
        new(Operation.Move, 8, Form.Di, Form.Pi), // 306: m68k_op_move_8_di_pi
        new(Operation.Move, 8, Form.Di, Form.Pi7), // 307: m68k_op_move_8_di_pi7
        new(Operation.Move, 8, Form.Di, Form.Pd), // 308: m68k_op_move_8_di_pd
        new(Operation.Move, 8, Form.Di, Form.Pd7), // 309: m68k_op_move_8_di_pd7
        new(Operation.Move, 8, Form.Di, Form.Di), // 310: m68k_op_move_8_di_di
        new(Operation.Move, 8, Form.Di, Form.Ix), // 311: m68k_op_move_8_di_ix
        new(Operation.Move, 8, Form.Di, Form.Aw), // 312: m68k_op_move_8_di_aw
        new(Operation.Move, 8, Form.Di, Form.Al), // 313: m68k_op_move_8_di_al
        new(Operation.Move, 8, Form.Di, Form.Pcdi), // 314: m68k_op_move_8_di_pcdi
        new(Operation.Move, 8, Form.Di, Form.Pcix), // 315: m68k_op_move_8_di_pcix
        new(Operation.Move, 8, Form.Di, Form.I), // 316: m68k_op_move_8_di_i
        new(Operation.Move, 8, Form.Ix, Form.D), // 317: m68k_op_move_8_ix_d
        new(Operation.Move, 8, Form.Ix, Form.Ai), // 318: m68k_op_move_8_ix_ai
        new(Operation.Move, 8, Form.Ix, Form.Pi), // 319: m68k_op_move_8_ix_pi
        new(Operation.Move, 8, Form.Ix, Form.Pi7), // 320: m68k_op_move_8_ix_pi7
        new(Operation.Move, 8, Form.Ix, Form.Pd), // 321: m68k_op_move_8_ix_pd
        new(Operation.Move, 8, Form.Ix, Form.Pd7), // 322: m68k_op_move_8_ix_pd7
        new(Operation.Move, 8, Form.Ix, Form.Di), // 323: m68k_op_move_8_ix_di
        new(Operation.Move, 8, Form.Ix, Form.Ix), // 324: m68k_op_move_8_ix_ix
        new(Operation.Move, 8, Form.Ix, Form.Aw), // 325: m68k_op_move_8_ix_aw
        new(Operation.Move, 8, Form.Ix, Form.Al), // 326: m68k_op_move_8_ix_al
        new(Operation.Move, 8, Form.Ix, Form.Pcdi), // 327: m68k_op_move_8_ix_pcdi
        new(Operation.Move, 8, Form.Ix, Form.Pcix), // 328: m68k_op_move_8_ix_pcix
        new(Operation.Move, 8, Form.Ix, Form.I), // 329: m68k_op_move_8_ix_i
        new(Operation.Move, 8, Form.Aw, Form.D), // 330: m68k_op_move_8_aw_d
        new(Operation.Move, 8, Form.Aw, Form.Ai), // 331: m68k_op_move_8_aw_ai
        new(Operation.Move, 8, Form.Aw, Form.Pi), // 332: m68k_op_move_8_aw_pi
        new(Operation.Move, 8, Form.Aw, Form.Pi7), // 333: m68k_op_move_8_aw_pi7
        new(Operation.Move, 8, Form.Aw, Form.Pd), // 334: m68k_op_move_8_aw_pd
        new(Operation.Move, 8, Form.Aw, Form.Pd7), // 335: m68k_op_move_8_aw_pd7
        new(Operation.Move, 8, Form.Aw, Form.Di), // 336: m68k_op_move_8_aw_di
        new(Operation.Move, 8, Form.Aw, Form.Ix), // 337: m68k_op_move_8_aw_ix
        new(Operation.Move, 8, Form.Aw, Form.Aw), // 338: m68k_op_move_8_aw_aw
        new(Operation.Move, 8, Form.Aw, Form.Al), // 339: m68k_op_move_8_aw_al
        new(Operation.Move, 8, Form.Aw, Form.Pcdi), // 340: m68k_op_move_8_aw_pcdi
        new(Operation.Move, 8, Form.Aw, Form.Pcix), // 341: m68k_op_move_8_aw_pcix
        new(Operation.Move, 8, Form.Aw, Form.I), // 342: m68k_op_move_8_aw_i
        new(Operation.Move, 8, Form.Al, Form.D), // 343: m68k_op_move_8_al_d
        new(Operation.Move, 8, Form.Al, Form.Ai), // 344: m68k_op_move_8_al_ai
        new(Operation.Move, 8, Form.Al, Form.Pi), // 345: m68k_op_move_8_al_pi
        new(Operation.Move, 8, Form.Al, Form.Pi7), // 346: m68k_op_move_8_al_pi7
        new(Operation.Move, 8, Form.Al, Form.Pd), // 347: m68k_op_move_8_al_pd
        new(Operation.Move, 8, Form.Al, Form.Pd7), // 348: m68k_op_move_8_al_pd7
        new(Operation.Move, 8, Form.Al, Form.Di), // 349: m68k_op_move_8_al_di
        new(Operation.Move, 8, Form.Al, Form.Ix), // 350: m68k_op_move_8_al_ix
        new(Operation.Move, 8, Form.Al, Form.Aw), // 351: m68k_op_move_8_al_aw
        new(Operation.Move, 8, Form.Al, Form.Al), // 352: m68k_op_move_8_al_al
        new(Operation.Move, 8, Form.Al, Form.Pcdi), // 353: m68k_op_move_8_al_pcdi
        new(Operation.Move, 8, Form.Al, Form.Pcix), // 354: m68k_op_move_8_al_pcix
        new(Operation.Move, 8, Form.Al, Form.I), // 355: m68k_op_move_8_al_i
        new(Operation.Move, 8, Form.Pi7, Form.D), // 356: m68k_op_move_8_pi7_d
        new(Operation.Move, 8, Form.Pi7, Form.Ai), // 357: m68k_op_move_8_pi7_ai
        new(Operation.Move, 8, Form.Pi7, Form.Pi), // 358: m68k_op_move_8_pi7_pi
        new(Operation.Move, 8, Form.Pi7, Form.Pi7), // 359: m68k_op_move_8_pi7_pi7
        new(Operation.Move, 8, Form.Pi7, Form.Pd), // 360: m68k_op_move_8_pi7_pd
        new(Operation.Move, 8, Form.Pi7, Form.Pd7), // 361: m68k_op_move_8_pi7_pd7
        new(Operation.Move, 8, Form.Pi7, Form.Di), // 362: m68k_op_move_8_pi7_di
        new(Operation.Move, 8, Form.Pi7, Form.Ix), // 363: m68k_op_move_8_pi7_ix
        new(Operation.Move, 8, Form.Pi7, Form.Aw), // 364: m68k_op_move_8_pi7_aw
        new(Operation.Move, 8, Form.Pi7, Form.Al), // 365: m68k_op_move_8_pi7_al
        new(Operation.Move, 8, Form.Pi7, Form.Pcdi), // 366: m68k_op_move_8_pi7_pcdi
        new(Operation.Move, 8, Form.Pi7, Form.Pcix), // 367: m68k_op_move_8_pi7_pcix
        new(Operation.Move, 8, Form.Pi7, Form.I), // 368: m68k_op_move_8_pi7_i
        new(Operation.Move, 8, Form.Pd7, Form.D), // 369: m68k_op_move_8_pd7_d
        new(Operation.Move, 8, Form.Pd7, Form.Ai), // 370: m68k_op_move_8_pd7_ai
        new(Operation.Move, 8, Form.Pd7, Form.Pi), // 371: m68k_op_move_8_pd7_pi
        new(Operation.Move, 8, Form.Pd7, Form.Pi7), // 372: m68k_op_move_8_pd7_pi7
        new(Operation.Move, 8, Form.Pd7, Form.Pd), // 373: m68k_op_move_8_pd7_pd
        new(Operation.Move, 8, Form.Pd7, Form.Pd7), // 374: m68k_op_move_8_pd7_pd7
        new(Operation.Move, 8, Form.Pd7, Form.Di), // 375: m68k_op_move_8_pd7_di
        new(Operation.Move, 8, Form.Pd7, Form.Ix), // 376: m68k_op_move_8_pd7_ix
        new(Operation.Move, 8, Form.Pd7, Form.Aw), // 377: m68k_op_move_8_pd7_aw
        new(Operation.Move, 8, Form.Pd7, Form.Al), // 378: m68k_op_move_8_pd7_al
        new(Operation.Move, 8, Form.Pd7, Form.Pcdi), // 379: m68k_op_move_8_pd7_pcdi
        new(Operation.Move, 8, Form.Pd7, Form.Pcix), // 380: m68k_op_move_8_pd7_pcix
        new(Operation.Move, 8, Form.Pd7, Form.I), // 381: m68k_op_move_8_pd7_i
        new(Operation.Move, 32, Form.D, Form.D), // 382: m68k_op_move_32_d_d
        new(Operation.Move, 32, Form.D, Form.A), // 383: m68k_op_move_32_d_a
        new(Operation.Move, 32, Form.D, Form.Ai), // 384: m68k_op_move_32_d_ai
        new(Operation.Move, 32, Form.D, Form.Pi), // 385: m68k_op_move_32_d_pi
        new(Operation.Move, 32, Form.D, Form.Pd), // 386: m68k_op_move_32_d_pd
        new(Operation.Move, 32, Form.D, Form.Di), // 387: m68k_op_move_32_d_di
        new(Operation.Move, 32, Form.D, Form.Ix), // 388: m68k_op_move_32_d_ix
        new(Operation.Move, 32, Form.D, Form.Aw), // 389: m68k_op_move_32_d_aw
        new(Operation.Move, 32, Form.D, Form.Al), // 390: m68k_op_move_32_d_al
        new(Operation.Move, 32, Form.D, Form.Pcdi), // 391: m68k_op_move_32_d_pcdi
        new(Operation.Move, 32, Form.D, Form.Pcix), // 392: m68k_op_move_32_d_pcix
        new(Operation.Move, 32, Form.D, Form.I), // 393: m68k_op_move_32_d_i
        new(Operation.Movea, 32, Form.D), // 394: m68k_op_movea_32_d
        new(Operation.Movea, 32, Form.A), // 395: m68k_op_movea_32_a
        new(Operation.Movea, 32, Form.Ai), // 396: m68k_op_movea_32_ai
        new(Operation.Movea, 32, Form.Pi), // 397: m68k_op_movea_32_pi
        new(Operation.Movea, 32, Form.Pd), // 398: m68k_op_movea_32_pd
        new(Operation.Movea, 32, Form.Di), // 399: m68k_op_movea_32_di
        new(Operation.Movea, 32, Form.Ix), // 400: m68k_op_movea_32_ix
        new(Operation.Movea, 32, Form.Aw), // 401: m68k_op_movea_32_aw
        new(Operation.Movea, 32, Form.Al), // 402: m68k_op_movea_32_al
        new(Operation.Movea, 32, Form.Pcdi), // 403: m68k_op_movea_32_pcdi
        new(Operation.Movea, 32, Form.Pcix), // 404: m68k_op_movea_32_pcix
        new(Operation.Movea, 32, Form.I), // 405: m68k_op_movea_32_i
        new(Operation.Move, 32, Form.Ai, Form.D), // 406: m68k_op_move_32_ai_d
        new(Operation.Move, 32, Form.Ai, Form.A), // 407: m68k_op_move_32_ai_a
        new(Operation.Move, 32, Form.Ai, Form.Ai), // 408: m68k_op_move_32_ai_ai
        new(Operation.Move, 32, Form.Ai, Form.Pi), // 409: m68k_op_move_32_ai_pi
        new(Operation.Move, 32, Form.Ai, Form.Pd), // 410: m68k_op_move_32_ai_pd
        new(Operation.Move, 32, Form.Ai, Form.Di), // 411: m68k_op_move_32_ai_di
        new(Operation.Move, 32, Form.Ai, Form.Ix), // 412: m68k_op_move_32_ai_ix
        new(Operation.Move, 32, Form.Ai, Form.Aw), // 413: m68k_op_move_32_ai_aw
        new(Operation.Move, 32, Form.Ai, Form.Al), // 414: m68k_op_move_32_ai_al
        new(Operation.Move, 32, Form.Ai, Form.Pcdi), // 415: m68k_op_move_32_ai_pcdi
        new(Operation.Move, 32, Form.Ai, Form.Pcix), // 416: m68k_op_move_32_ai_pcix
        new(Operation.Move, 32, Form.Ai, Form.I), // 417: m68k_op_move_32_ai_i
        new(Operation.Move, 32, Form.Pi, Form.D), // 418: m68k_op_move_32_pi_d
        new(Operation.Move, 32, Form.Pi, Form.A), // 419: m68k_op_move_32_pi_a
        new(Operation.Move, 32, Form.Pi, Form.Ai), // 420: m68k_op_move_32_pi_ai
        new(Operation.Move, 32, Form.Pi, Form.Pi), // 421: m68k_op_move_32_pi_pi
        new(Operation.Move, 32, Form.Pi, Form.Pd), // 422: m68k_op_move_32_pi_pd
        new(Operation.Move, 32, Form.Pi, Form.Di), // 423: m68k_op_move_32_pi_di
        new(Operation.Move, 32, Form.Pi, Form.Ix), // 424: m68k_op_move_32_pi_ix
        new(Operation.Move, 32, Form.Pi, Form.Aw), // 425: m68k_op_move_32_pi_aw
        new(Operation.Move, 32, Form.Pi, Form.Al), // 426: m68k_op_move_32_pi_al
        new(Operation.Move, 32, Form.Pi, Form.Pcdi), // 427: m68k_op_move_32_pi_pcdi
        new(Operation.Move, 32, Form.Pi, Form.Pcix), // 428: m68k_op_move_32_pi_pcix
        new(Operation.Move, 32, Form.Pi, Form.I), // 429: m68k_op_move_32_pi_i
        new(Operation.Move, 32, Form.Pd, Form.D), // 430: m68k_op_move_32_pd_d
        new(Operation.Move, 32, Form.Pd, Form.A), // 431: m68k_op_move_32_pd_a
        new(Operation.Move, 32, Form.Pd, Form.Ai), // 432: m68k_op_move_32_pd_ai
        new(Operation.Move, 32, Form.Pd, Form.Pi), // 433: m68k_op_move_32_pd_pi
        new(Operation.Move, 32, Form.Pd, Form.Pd), // 434: m68k_op_move_32_pd_pd
        new(Operation.Move, 32, Form.Pd, Form.Di), // 435: m68k_op_move_32_pd_di
        new(Operation.Move, 32, Form.Pd, Form.Ix), // 436: m68k_op_move_32_pd_ix
        new(Operation.Move, 32, Form.Pd, Form.Aw), // 437: m68k_op_move_32_pd_aw
        new(Operation.Move, 32, Form.Pd, Form.Al), // 438: m68k_op_move_32_pd_al
        new(Operation.Move, 32, Form.Pd, Form.Pcdi), // 439: m68k_op_move_32_pd_pcdi
        new(Operation.Move, 32, Form.Pd, Form.Pcix), // 440: m68k_op_move_32_pd_pcix
        new(Operation.Move, 32, Form.Pd, Form.I), // 441: m68k_op_move_32_pd_i
        new(Operation.Move, 32, Form.Di, Form.D), // 442: m68k_op_move_32_di_d
        new(Operation.Move, 32, Form.Di, Form.A), // 443: m68k_op_move_32_di_a
        new(Operation.Move, 32, Form.Di, Form.Ai), // 444: m68k_op_move_32_di_ai
        new(Operation.Move, 32, Form.Di, Form.Pi), // 445: m68k_op_move_32_di_pi
        new(Operation.Move, 32, Form.Di, Form.Pd), // 446: m68k_op_move_32_di_pd
        new(Operation.Move, 32, Form.Di, Form.Di), // 447: m68k_op_move_32_di_di
        new(Operation.Move, 32, Form.Di, Form.Ix), // 448: m68k_op_move_32_di_ix
        new(Operation.Move, 32, Form.Di, Form.Aw), // 449: m68k_op_move_32_di_aw
        new(Operation.Move, 32, Form.Di, Form.Al), // 450: m68k_op_move_32_di_al
        new(Operation.Move, 32, Form.Di, Form.Pcdi), // 451: m68k_op_move_32_di_pcdi
        new(Operation.Move, 32, Form.Di, Form.Pcix), // 452: m68k_op_move_32_di_pcix
        new(Operation.Move, 32, Form.Di, Form.I), // 453: m68k_op_move_32_di_i
        new(Operation.Move, 32, Form.Ix, Form.D), // 454: m68k_op_move_32_ix_d
        new(Operation.Move, 32, Form.Ix, Form.A), // 455: m68k_op_move_32_ix_a
        new(Operation.Move, 32, Form.Ix, Form.Ai), // 456: m68k_op_move_32_ix_ai
        new(Operation.Move, 32, Form.Ix, Form.Pi), // 457: m68k_op_move_32_ix_pi
        new(Operation.Move, 32, Form.Ix, Form.Pd), // 458: m68k_op_move_32_ix_pd
        new(Operation.Move, 32, Form.Ix, Form.Di), // 459: m68k_op_move_32_ix_di
        new(Operation.Move, 32, Form.Ix, Form.Ix), // 460: m68k_op_move_32_ix_ix
        new(Operation.Move, 32, Form.Ix, Form.Aw), // 461: m68k_op_move_32_ix_aw
        new(Operation.Move, 32, Form.Ix, Form.Al), // 462: m68k_op_move_32_ix_al
        new(Operation.Move, 32, Form.Ix, Form.Pcdi), // 463: m68k_op_move_32_ix_pcdi
        new(Operation.Move, 32, Form.Ix, Form.Pcix), // 464: m68k_op_move_32_ix_pcix
        new(Operation.Move, 32, Form.Ix, Form.I), // 465: m68k_op_move_32_ix_i
        new(Operation.Move, 32, Form.Aw, Form.D), // 466: m68k_op_move_32_aw_d
        new(Operation.Move, 32, Form.Aw, Form.A), // 467: m68k_op_move_32_aw_a
        new(Operation.Move, 32, Form.Aw, Form.Ai), // 468: m68k_op_move_32_aw_ai
        new(Operation.Move, 32, Form.Aw, Form.Pi), // 469: m68k_op_move_32_aw_pi
        new(Operation.Move, 32, Form.Aw, Form.Pd), // 470: m68k_op_move_32_aw_pd
        new(Operation.Move, 32, Form.Aw, Form.Di), // 471: m68k_op_move_32_aw_di
        new(Operation.Move, 32, Form.Aw, Form.Ix), // 472: m68k_op_move_32_aw_ix
        new(Operation.Move, 32, Form.Aw, Form.Aw), // 473: m68k_op_move_32_aw_aw
        new(Operation.Move, 32, Form.Aw, Form.Al), // 474: m68k_op_move_32_aw_al
        new(Operation.Move, 32, Form.Aw, Form.Pcdi), // 475: m68k_op_move_32_aw_pcdi
        new(Operation.Move, 32, Form.Aw, Form.Pcix), // 476: m68k_op_move_32_aw_pcix
        new(Operation.Move, 32, Form.Aw, Form.I), // 477: m68k_op_move_32_aw_i
        new(Operation.Move, 32, Form.Al, Form.D), // 478: m68k_op_move_32_al_d
        new(Operation.Move, 32, Form.Al, Form.A), // 479: m68k_op_move_32_al_a
        new(Operation.Move, 32, Form.Al, Form.Ai), // 480: m68k_op_move_32_al_ai
        new(Operation.Move, 32, Form.Al, Form.Pi), // 481: m68k_op_move_32_al_pi
        new(Operation.Move, 32, Form.Al, Form.Pd), // 482: m68k_op_move_32_al_pd
        new(Operation.Move, 32, Form.Al, Form.Di), // 483: m68k_op_move_32_al_di
        new(Operation.Move, 32, Form.Al, Form.Ix), // 484: m68k_op_move_32_al_ix
        new(Operation.Move, 32, Form.Al, Form.Aw), // 485: m68k_op_move_32_al_aw
        new(Operation.Move, 32, Form.Al, Form.Al), // 486: m68k_op_move_32_al_al
        new(Operation.Move, 32, Form.Al, Form.Pcdi), // 487: m68k_op_move_32_al_pcdi
        new(Operation.Move, 32, Form.Al, Form.Pcix), // 488: m68k_op_move_32_al_pcix
        new(Operation.Move, 32, Form.Al, Form.I), // 489: m68k_op_move_32_al_i
        new(Operation.Move, 16, Form.D, Form.D), // 490: m68k_op_move_16_d_d
        new(Operation.Move, 16, Form.D, Form.A), // 491: m68k_op_move_16_d_a
        new(Operation.Move, 16, Form.D, Form.Ai), // 492: m68k_op_move_16_d_ai
        new(Operation.Move, 16, Form.D, Form.Pi), // 493: m68k_op_move_16_d_pi
        new(Operation.Move, 16, Form.D, Form.Pd), // 494: m68k_op_move_16_d_pd
        new(Operation.Move, 16, Form.D, Form.Di), // 495: m68k_op_move_16_d_di
        new(Operation.Move, 16, Form.D, Form.Ix), // 496: m68k_op_move_16_d_ix
        new(Operation.Move, 16, Form.D, Form.Aw), // 497: m68k_op_move_16_d_aw
        new(Operation.Move, 16, Form.D, Form.Al), // 498: m68k_op_move_16_d_al
        new(Operation.Move, 16, Form.D, Form.Pcdi), // 499: m68k_op_move_16_d_pcdi
        new(Operation.Move, 16, Form.D, Form.Pcix), // 500: m68k_op_move_16_d_pcix
        new(Operation.Move, 16, Form.D, Form.I), // 501: m68k_op_move_16_d_i
        new(Operation.Movea, 16, Form.D), // 502: m68k_op_movea_16_d
        new(Operation.Movea, 16, Form.A), // 503: m68k_op_movea_16_a
        new(Operation.Movea, 16, Form.Ai), // 504: m68k_op_movea_16_ai
        new(Operation.Movea, 16, Form.Pi), // 505: m68k_op_movea_16_pi
        new(Operation.Movea, 16, Form.Pd), // 506: m68k_op_movea_16_pd
        new(Operation.Movea, 16, Form.Di), // 507: m68k_op_movea_16_di
        new(Operation.Movea, 16, Form.Ix), // 508: m68k_op_movea_16_ix
        new(Operation.Movea, 16, Form.Aw), // 509: m68k_op_movea_16_aw
        new(Operation.Movea, 16, Form.Al), // 510: m68k_op_movea_16_al
        new(Operation.Movea, 16, Form.Pcdi), // 511: m68k_op_movea_16_pcdi
        new(Operation.Movea, 16, Form.Pcix), // 512: m68k_op_movea_16_pcix
        new(Operation.Movea, 16, Form.I), // 513: m68k_op_movea_16_i
        new(Operation.Move, 16, Form.Ai, Form.D), // 514: m68k_op_move_16_ai_d
        new(Operation.Move, 16, Form.Ai, Form.A), // 515: m68k_op_move_16_ai_a
        new(Operation.Move, 16, Form.Ai, Form.Ai), // 516: m68k_op_move_16_ai_ai
        new(Operation.Move, 16, Form.Ai, Form.Pi), // 517: m68k_op_move_16_ai_pi
        new(Operation.Move, 16, Form.Ai, Form.Pd), // 518: m68k_op_move_16_ai_pd
        new(Operation.Move, 16, Form.Ai, Form.Di), // 519: m68k_op_move_16_ai_di
        new(Operation.Move, 16, Form.Ai, Form.Ix), // 520: m68k_op_move_16_ai_ix
        new(Operation.Move, 16, Form.Ai, Form.Aw), // 521: m68k_op_move_16_ai_aw
        new(Operation.Move, 16, Form.Ai, Form.Al), // 522: m68k_op_move_16_ai_al
        new(Operation.Move, 16, Form.Ai, Form.Pcdi), // 523: m68k_op_move_16_ai_pcdi
        new(Operation.Move, 16, Form.Ai, Form.Pcix), // 524: m68k_op_move_16_ai_pcix
        new(Operation.Move, 16, Form.Ai, Form.I), // 525: m68k_op_move_16_ai_i
        new(Operation.Move, 16, Form.Pi, Form.D), // 526: m68k_op_move_16_pi_d
        new(Operation.Move, 16, Form.Pi, Form.A), // 527: m68k_op_move_16_pi_a
        new(Operation.Move, 16, Form.Pi, Form.Ai), // 528: m68k_op_move_16_pi_ai
        new(Operation.Move, 16, Form.Pi, Form.Pi), // 529: m68k_op_move_16_pi_pi
        new(Operation.Move, 16, Form.Pi, Form.Pd), // 530: m68k_op_move_16_pi_pd
        new(Operation.Move, 16, Form.Pi, Form.Di), // 531: m68k_op_move_16_pi_di
        new(Operation.Move, 16, Form.Pi, Form.Ix), // 532: m68k_op_move_16_pi_ix
        new(Operation.Move, 16, Form.Pi, Form.Aw), // 533: m68k_op_move_16_pi_aw
        new(Operation.Move, 16, Form.Pi, Form.Al), // 534: m68k_op_move_16_pi_al
        new(Operation.Move, 16, Form.Pi, Form.Pcdi), // 535: m68k_op_move_16_pi_pcdi
        new(Operation.Move, 16, Form.Pi, Form.Pcix), // 536: m68k_op_move_16_pi_pcix
        new(Operation.Move, 16, Form.Pi, Form.I), // 537: m68k_op_move_16_pi_i
        new(Operation.Move, 16, Form.Pd, Form.D), // 538: m68k_op_move_16_pd_d
        new(Operation.Move, 16, Form.Pd, Form.A), // 539: m68k_op_move_16_pd_a
        new(Operation.Move, 16, Form.Pd, Form.Ai), // 540: m68k_op_move_16_pd_ai
        new(Operation.Move, 16, Form.Pd, Form.Pi), // 541: m68k_op_move_16_pd_pi
        new(Operation.Move, 16, Form.Pd, Form.Pd), // 542: m68k_op_move_16_pd_pd
        new(Operation.Move, 16, Form.Pd, Form.Di), // 543: m68k_op_move_16_pd_di
        new(Operation.Move, 16, Form.Pd, Form.Ix), // 544: m68k_op_move_16_pd_ix
        new(Operation.Move, 16, Form.Pd, Form.Aw), // 545: m68k_op_move_16_pd_aw
        new(Operation.Move, 16, Form.Pd, Form.Al), // 546: m68k_op_move_16_pd_al
        new(Operation.Move, 16, Form.Pd, Form.Pcdi), // 547: m68k_op_move_16_pd_pcdi
        new(Operation.Move, 16, Form.Pd, Form.Pcix), // 548: m68k_op_move_16_pd_pcix
        new(Operation.Move, 16, Form.Pd, Form.I), // 549: m68k_op_move_16_pd_i
        new(Operation.Move, 16, Form.Di, Form.D), // 550: m68k_op_move_16_di_d
        new(Operation.Move, 16, Form.Di, Form.A), // 551: m68k_op_move_16_di_a
        new(Operation.Move, 16, Form.Di, Form.Ai), // 552: m68k_op_move_16_di_ai
        new(Operation.Move, 16, Form.Di, Form.Pi), // 553: m68k_op_move_16_di_pi
        new(Operation.Move, 16, Form.Di, Form.Pd), // 554: m68k_op_move_16_di_pd
        new(Operation.Move, 16, Form.Di, Form.Di), // 555: m68k_op_move_16_di_di
        new(Operation.Move, 16, Form.Di, Form.Ix), // 556: m68k_op_move_16_di_ix
        new(Operation.Move, 16, Form.Di, Form.Aw), // 557: m68k_op_move_16_di_aw
        new(Operation.Move, 16, Form.Di, Form.Al), // 558: m68k_op_move_16_di_al
        new(Operation.Move, 16, Form.Di, Form.Pcdi), // 559: m68k_op_move_16_di_pcdi
        new(Operation.Move, 16, Form.Di, Form.Pcix), // 560: m68k_op_move_16_di_pcix
        new(Operation.Move, 16, Form.Di, Form.I), // 561: m68k_op_move_16_di_i
        new(Operation.Move, 16, Form.Ix, Form.D), // 562: m68k_op_move_16_ix_d
        new(Operation.Move, 16, Form.Ix, Form.A), // 563: m68k_op_move_16_ix_a
        new(Operation.Move, 16, Form.Ix, Form.Ai), // 564: m68k_op_move_16_ix_ai
        new(Operation.Move, 16, Form.Ix, Form.Pi), // 565: m68k_op_move_16_ix_pi
        new(Operation.Move, 16, Form.Ix, Form.Pd), // 566: m68k_op_move_16_ix_pd
        new(Operation.Move, 16, Form.Ix, Form.Di), // 567: m68k_op_move_16_ix_di
        new(Operation.Move, 16, Form.Ix, Form.Ix), // 568: m68k_op_move_16_ix_ix
        new(Operation.Move, 16, Form.Ix, Form.Aw), // 569: m68k_op_move_16_ix_aw
        new(Operation.Move, 16, Form.Ix, Form.Al), // 570: m68k_op_move_16_ix_al
        new(Operation.Move, 16, Form.Ix, Form.Pcdi), // 571: m68k_op_move_16_ix_pcdi
        new(Operation.Move, 16, Form.Ix, Form.Pcix), // 572: m68k_op_move_16_ix_pcix
        new(Operation.Move, 16, Form.Ix, Form.I), // 573: m68k_op_move_16_ix_i
        new(Operation.Move, 16, Form.Aw, Form.D), // 574: m68k_op_move_16_aw_d
        new(Operation.Move, 16, Form.Aw, Form.A), // 575: m68k_op_move_16_aw_a
        new(Operation.Move, 16, Form.Aw, Form.Ai), // 576: m68k_op_move_16_aw_ai
        new(Operation.Move, 16, Form.Aw, Form.Pi), // 577: m68k_op_move_16_aw_pi
        new(Operation.Move, 16, Form.Aw, Form.Pd), // 578: m68k_op_move_16_aw_pd
        new(Operation.Move, 16, Form.Aw, Form.Di), // 579: m68k_op_move_16_aw_di
        new(Operation.Move, 16, Form.Aw, Form.Ix), // 580: m68k_op_move_16_aw_ix
        new(Operation.Move, 16, Form.Aw, Form.Aw), // 581: m68k_op_move_16_aw_aw
        new(Operation.Move, 16, Form.Aw, Form.Al), // 582: m68k_op_move_16_aw_al
        new(Operation.Move, 16, Form.Aw, Form.Pcdi), // 583: m68k_op_move_16_aw_pcdi
        new(Operation.Move, 16, Form.Aw, Form.Pcix), // 584: m68k_op_move_16_aw_pcix
        new(Operation.Move, 16, Form.Aw, Form.I), // 585: m68k_op_move_16_aw_i
        new(Operation.Move, 16, Form.Al, Form.D), // 586: m68k_op_move_16_al_d
        new(Operation.Move, 16, Form.Al, Form.A), // 587: m68k_op_move_16_al_a
        new(Operation.Move, 16, Form.Al, Form.Ai), // 588: m68k_op_move_16_al_ai
        new(Operation.Move, 16, Form.Al, Form.Pi), // 589: m68k_op_move_16_al_pi
        new(Operation.Move, 16, Form.Al, Form.Pd), // 590: m68k_op_move_16_al_pd
        new(Operation.Move, 16, Form.Al, Form.Di), // 591: m68k_op_move_16_al_di
        new(Operation.Move, 16, Form.Al, Form.Ix), // 592: m68k_op_move_16_al_ix
        new(Operation.Move, 16, Form.Al, Form.Aw), // 593: m68k_op_move_16_al_aw
        new(Operation.Move, 16, Form.Al, Form.Al), // 594: m68k_op_move_16_al_al
        new(Operation.Move, 16, Form.Al, Form.Pcdi), // 595: m68k_op_move_16_al_pcdi
        new(Operation.Move, 16, Form.Al, Form.Pcix), // 596: m68k_op_move_16_al_pcix
        new(Operation.Move, 16, Form.Al, Form.I), // 597: m68k_op_move_16_al_i
        new(Operation.Negx, 8, Form.D), // 598: m68k_op_negx_8_d
        new(Operation.Negx, 8, Form.Ai), // 599: m68k_op_negx_8_ai
        new(Operation.Negx, 8, Form.Pi), // 600: m68k_op_negx_8_pi
        new(Operation.Negx, 8, Form.Pi7), // 601: m68k_op_negx_8_pi7
        new(Operation.Negx, 8, Form.Pd), // 602: m68k_op_negx_8_pd
        new(Operation.Negx, 8, Form.Pd7), // 603: m68k_op_negx_8_pd7
        new(Operation.Negx, 8, Form.Di), // 604: m68k_op_negx_8_di
        new(Operation.Negx, 8, Form.Ix), // 605: m68k_op_negx_8_ix
        new(Operation.Negx, 8, Form.Aw), // 606: m68k_op_negx_8_aw
        new(Operation.Negx, 8, Form.Al), // 607: m68k_op_negx_8_al
        new(Operation.Negx, 16, Form.D), // 608: m68k_op_negx_16_d
        new(Operation.Negx, 16, Form.Ai), // 609: m68k_op_negx_16_ai
        new(Operation.Negx, 16, Form.Pi), // 610: m68k_op_negx_16_pi
        new(Operation.Negx, 16, Form.Pd), // 611: m68k_op_negx_16_pd
        new(Operation.Negx, 16, Form.Di), // 612: m68k_op_negx_16_di
        new(Operation.Negx, 16, Form.Ix), // 613: m68k_op_negx_16_ix
        new(Operation.Negx, 16, Form.Aw), // 614: m68k_op_negx_16_aw
        new(Operation.Negx, 16, Form.Al), // 615: m68k_op_negx_16_al
        new(Operation.Negx, 32, Form.D), // 616: m68k_op_negx_32_d
        new(Operation.Negx, 32, Form.Ai), // 617: m68k_op_negx_32_ai
        new(Operation.Negx, 32, Form.Pi), // 618: m68k_op_negx_32_pi
        new(Operation.Negx, 32, Form.Pd), // 619: m68k_op_negx_32_pd
        new(Operation.Negx, 32, Form.Di), // 620: m68k_op_negx_32_di
        new(Operation.Negx, 32, Form.Ix), // 621: m68k_op_negx_32_ix
        new(Operation.Negx, 32, Form.Aw), // 622: m68k_op_negx_32_aw
        new(Operation.Negx, 32, Form.Al), // 623: m68k_op_negx_32_al
        new(Operation.Move, 16, Form.Frs, Form.D), // 624: m68k_op_move_16_frs_d
        new(Operation.Move, 16, Form.Frs, Form.Ai), // 625: m68k_op_move_16_frs_ai
        new(Operation.Move, 16, Form.Frs, Form.Pi), // 626: m68k_op_move_16_frs_pi
        new(Operation.Move, 16, Form.Frs, Form.Pd), // 627: m68k_op_move_16_frs_pd
        new(Operation.Move, 16, Form.Frs, Form.Di), // 628: m68k_op_move_16_frs_di
        new(Operation.Move, 16, Form.Frs, Form.Ix), // 629: m68k_op_move_16_frs_ix
        new(Operation.Move, 16, Form.Frs, Form.Aw), // 630: m68k_op_move_16_frs_aw
        new(Operation.Move, 16, Form.Frs, Form.Al), // 631: m68k_op_move_16_frs_al
        new(Operation.Chk, 16, Form.D), // 632: m68k_op_chk_16_d
        new(Operation.Chk, 16, Form.Ai), // 633: m68k_op_chk_16_ai
        new(Operation.Chk, 16, Form.Pi), // 634: m68k_op_chk_16_pi
        new(Operation.Chk, 16, Form.Pd), // 635: m68k_op_chk_16_pd
        new(Operation.Chk, 16, Form.Di), // 636: m68k_op_chk_16_di
        new(Operation.Chk, 16, Form.Ix), // 637: m68k_op_chk_16_ix
        new(Operation.Chk, 16, Form.Aw), // 638: m68k_op_chk_16_aw
        new(Operation.Chk, 16, Form.Al), // 639: m68k_op_chk_16_al
        new(Operation.Chk, 16, Form.Pcdi), // 640: m68k_op_chk_16_pcdi
        new(Operation.Chk, 16, Form.Pcix), // 641: m68k_op_chk_16_pcix
        new(Operation.Chk, 16, Form.I), // 642: m68k_op_chk_16_i
        new(Operation.Lea, 32, Form.Ai), // 643: m68k_op_lea_32_ai
        new(Operation.Lea, 32, Form.Di), // 644: m68k_op_lea_32_di
        new(Operation.Lea, 32, Form.Ix), // 645: m68k_op_lea_32_ix
        new(Operation.Lea, 32, Form.Aw), // 646: m68k_op_lea_32_aw
        new(Operation.Lea, 32, Form.Al), // 647: m68k_op_lea_32_al
        new(Operation.Lea, 32, Form.Pcdi), // 648: m68k_op_lea_32_pcdi
        new(Operation.Lea, 32, Form.Pcix), // 649: m68k_op_lea_32_pcix
        new(Operation.Clr, 8, Form.D), // 650: m68k_op_clr_8_d
        new(Operation.Clr, 8, Form.Ai), // 651: m68k_op_clr_8_ai
        new(Operation.Clr, 8, Form.Pi), // 652: m68k_op_clr_8_pi
        new(Operation.Clr, 8, Form.Pi7), // 653: m68k_op_clr_8_pi7
        new(Operation.Clr, 8, Form.Pd), // 654: m68k_op_clr_8_pd
        new(Operation.Clr, 8, Form.Pd7), // 655: m68k_op_clr_8_pd7
        new(Operation.Clr, 8, Form.Di), // 656: m68k_op_clr_8_di
        new(Operation.Clr, 8, Form.Ix), // 657: m68k_op_clr_8_ix
        new(Operation.Clr, 8, Form.Aw), // 658: m68k_op_clr_8_aw
        new(Operation.Clr, 8, Form.Al), // 659: m68k_op_clr_8_al
        new(Operation.Clr, 16, Form.D), // 660: m68k_op_clr_16_d
        new(Operation.Clr, 16, Form.Ai), // 661: m68k_op_clr_16_ai
        new(Operation.Clr, 16, Form.Pi), // 662: m68k_op_clr_16_pi
        new(Operation.Clr, 16, Form.Pd), // 663: m68k_op_clr_16_pd
        new(Operation.Clr, 16, Form.Di), // 664: m68k_op_clr_16_di
        new(Operation.Clr, 16, Form.Ix), // 665: m68k_op_clr_16_ix
        new(Operation.Clr, 16, Form.Aw), // 666: m68k_op_clr_16_aw
        new(Operation.Clr, 16, Form.Al), // 667: m68k_op_clr_16_al
        new(Operation.Clr, 32, Form.D), // 668: m68k_op_clr_32_d
        new(Operation.Clr, 32, Form.Ai), // 669: m68k_op_clr_32_ai
        new(Operation.Clr, 32, Form.Pi), // 670: m68k_op_clr_32_pi
        new(Operation.Clr, 32, Form.Pd), // 671: m68k_op_clr_32_pd
        new(Operation.Clr, 32, Form.Di), // 672: m68k_op_clr_32_di
        new(Operation.Clr, 32, Form.Ix), // 673: m68k_op_clr_32_ix
        new(Operation.Clr, 32, Form.Aw), // 674: m68k_op_clr_32_aw
        new(Operation.Clr, 32, Form.Al), // 675: m68k_op_clr_32_al
        new(Operation.Neg, 8, Form.D), // 676: m68k_op_neg_8_d
        new(Operation.Neg, 8, Form.Ai), // 677: m68k_op_neg_8_ai
        new(Operation.Neg, 8, Form.Pi), // 678: m68k_op_neg_8_pi
        new(Operation.Neg, 8, Form.Pi7), // 679: m68k_op_neg_8_pi7
        new(Operation.Neg, 8, Form.Pd), // 680: m68k_op_neg_8_pd
        new(Operation.Neg, 8, Form.Pd7), // 681: m68k_op_neg_8_pd7
        new(Operation.Neg, 8, Form.Di), // 682: m68k_op_neg_8_di
        new(Operation.Neg, 8, Form.Ix), // 683: m68k_op_neg_8_ix
        new(Operation.Neg, 8, Form.Aw), // 684: m68k_op_neg_8_aw
        new(Operation.Neg, 8, Form.Al), // 685: m68k_op_neg_8_al
        new(Operation.Neg, 16, Form.D), // 686: m68k_op_neg_16_d
        new(Operation.Neg, 16, Form.Ai), // 687: m68k_op_neg_16_ai
        new(Operation.Neg, 16, Form.Pi), // 688: m68k_op_neg_16_pi
        new(Operation.Neg, 16, Form.Pd), // 689: m68k_op_neg_16_pd
        new(Operation.Neg, 16, Form.Di), // 690: m68k_op_neg_16_di
        new(Operation.Neg, 16, Form.Ix), // 691: m68k_op_neg_16_ix
        new(Operation.Neg, 16, Form.Aw), // 692: m68k_op_neg_16_aw
        new(Operation.Neg, 16, Form.Al), // 693: m68k_op_neg_16_al
        new(Operation.Neg, 32, Form.D), // 694: m68k_op_neg_32_d
        new(Operation.Neg, 32, Form.Ai), // 695: m68k_op_neg_32_ai
        new(Operation.Neg, 32, Form.Pi), // 696: m68k_op_neg_32_pi
        new(Operation.Neg, 32, Form.Pd), // 697: m68k_op_neg_32_pd
        new(Operation.Neg, 32, Form.Di), // 698: m68k_op_neg_32_di
        new(Operation.Neg, 32, Form.Ix), // 699: m68k_op_neg_32_ix
        new(Operation.Neg, 32, Form.Aw), // 700: m68k_op_neg_32_aw
        new(Operation.Neg, 32, Form.Al), // 701: m68k_op_neg_32_al
        new(Operation.Move, 16, Form.Toc, Form.D), // 702: m68k_op_move_16_toc_d
        new(Operation.Move, 16, Form.Toc, Form.Ai), // 703: m68k_op_move_16_toc_ai
        new(Operation.Move, 16, Form.Toc, Form.Pi), // 704: m68k_op_move_16_toc_pi
        new(Operation.Move, 16, Form.Toc, Form.Pd), // 705: m68k_op_move_16_toc_pd
        new(Operation.Move, 16, Form.Toc, Form.Di), // 706: m68k_op_move_16_toc_di
        new(Operation.Move, 16, Form.Toc, Form.Ix), // 707: m68k_op_move_16_toc_ix
        new(Operation.Move, 16, Form.Toc, Form.Aw), // 708: m68k_op_move_16_toc_aw
        new(Operation.Move, 16, Form.Toc, Form.Al), // 709: m68k_op_move_16_toc_al
        new(Operation.Move, 16, Form.Toc, Form.Pcdi), // 710: m68k_op_move_16_toc_pcdi
        new(Operation.Move, 16, Form.Toc, Form.Pcix), // 711: m68k_op_move_16_toc_pcix
        new(Operation.Move, 16, Form.Toc, Form.I), // 712: m68k_op_move_16_toc_i
        new(Operation.Not, 8, Form.D), // 713: m68k_op_not_8_d
        new(Operation.Not, 8, Form.Ai), // 714: m68k_op_not_8_ai
        new(Operation.Not, 8, Form.Pi), // 715: m68k_op_not_8_pi
        new(Operation.Not, 8, Form.Pi7), // 716: m68k_op_not_8_pi7
        new(Operation.Not, 8, Form.Pd), // 717: m68k_op_not_8_pd
        new(Operation.Not, 8, Form.Pd7), // 718: m68k_op_not_8_pd7
        new(Operation.Not, 8, Form.Di), // 719: m68k_op_not_8_di
        new(Operation.Not, 8, Form.Ix), // 720: m68k_op_not_8_ix
        new(Operation.Not, 8, Form.Aw), // 721: m68k_op_not_8_aw
        new(Operation.Not, 8, Form.Al), // 722: m68k_op_not_8_al
        new(Operation.Not, 16, Form.D), // 723: m68k_op_not_16_d
        new(Operation.Not, 16, Form.Ai), // 724: m68k_op_not_16_ai
        new(Operation.Not, 16, Form.Pi), // 725: m68k_op_not_16_pi
        new(Operation.Not, 16, Form.Pd), // 726: m68k_op_not_16_pd
        new(Operation.Not, 16, Form.Di), // 727: m68k_op_not_16_di
        new(Operation.Not, 16, Form.Ix), // 728: m68k_op_not_16_ix
        new(Operation.Not, 16, Form.Aw), // 729: m68k_op_not_16_aw
        new(Operation.Not, 16, Form.Al), // 730: m68k_op_not_16_al
        new(Operation.Not, 32, Form.D), // 731: m68k_op_not_32_d
        new(Operation.Not, 32, Form.Ai), // 732: m68k_op_not_32_ai
        new(Operation.Not, 32, Form.Pi), // 733: m68k_op_not_32_pi
        new(Operation.Not, 32, Form.Pd), // 734: m68k_op_not_32_pd
        new(Operation.Not, 32, Form.Di), // 735: m68k_op_not_32_di
        new(Operation.Not, 32, Form.Ix), // 736: m68k_op_not_32_ix
        new(Operation.Not, 32, Form.Aw), // 737: m68k_op_not_32_aw
        new(Operation.Not, 32, Form.Al), // 738: m68k_op_not_32_al
        new(Operation.Move, 16, Form.Tos, Form.D), // 739: m68k_op_move_16_tos_d
        new(Operation.Move, 16, Form.Tos, Form.Ai), // 740: m68k_op_move_16_tos_ai
        new(Operation.Move, 16, Form.Tos, Form.Pi), // 741: m68k_op_move_16_tos_pi
        new(Operation.Move, 16, Form.Tos, Form.Pd), // 742: m68k_op_move_16_tos_pd
        new(Operation.Move, 16, Form.Tos, Form.Di), // 743: m68k_op_move_16_tos_di
        new(Operation.Move, 16, Form.Tos, Form.Ix), // 744: m68k_op_move_16_tos_ix
        new(Operation.Move, 16, Form.Tos, Form.Aw), // 745: m68k_op_move_16_tos_aw
        new(Operation.Move, 16, Form.Tos, Form.Al), // 746: m68k_op_move_16_tos_al
        new(Operation.Move, 16, Form.Tos, Form.Pcdi), // 747: m68k_op_move_16_tos_pcdi
        new(Operation.Move, 16, Form.Tos, Form.Pcix), // 748: m68k_op_move_16_tos_pcix
        new(Operation.Move, 16, Form.Tos, Form.I), // 749: m68k_op_move_16_tos_i
        new(Operation.Nbcd, 8, Form.D), // 750: m68k_op_nbcd_8_d
        new(Operation.Nbcd, 8, Form.Ai), // 751: m68k_op_nbcd_8_ai
        new(Operation.Nbcd, 8, Form.Pi), // 752: m68k_op_nbcd_8_pi
        new(Operation.Nbcd, 8, Form.Pi7), // 753: m68k_op_nbcd_8_pi7
        new(Operation.Nbcd, 8, Form.Pd), // 754: m68k_op_nbcd_8_pd
        new(Operation.Nbcd, 8, Form.Pd7), // 755: m68k_op_nbcd_8_pd7
        new(Operation.Nbcd, 8, Form.Di), // 756: m68k_op_nbcd_8_di
        new(Operation.Nbcd, 8, Form.Ix), // 757: m68k_op_nbcd_8_ix
        new(Operation.Nbcd, 8, Form.Aw), // 758: m68k_op_nbcd_8_aw
        new(Operation.Nbcd, 8, Form.Al), // 759: m68k_op_nbcd_8_al
        new(Operation.Swap, 32), // 760: m68k_op_swap_32
        new(Operation.Pea, 32, Form.Ai), // 761: m68k_op_pea_32_ai
        new(Operation.Pea, 32, Form.Di), // 762: m68k_op_pea_32_di
        new(Operation.Pea, 32, Form.Ix), // 763: m68k_op_pea_32_ix
        new(Operation.Pea, 32, Form.Aw), // 764: m68k_op_pea_32_aw
        new(Operation.Pea, 32, Form.Al), // 765: m68k_op_pea_32_al
        new(Operation.Pea, 32, Form.Pcdi), // 766: m68k_op_pea_32_pcdi
        new(Operation.Pea, 32, Form.Pcix), // 767: m68k_op_pea_32_pcix
        new(Operation.Ext, 16), // 768: m68k_op_ext_16
        new(Operation.Movem, 16, Form.Re, Form.Ai), // 769: m68k_op_movem_16_re_ai
        new(Operation.Movem, 16, Form.Re, Form.Pd), // 770: m68k_op_movem_16_re_pd
        new(Operation.Movem, 16, Form.Re, Form.Di), // 771: m68k_op_movem_16_re_di
        new(Operation.Movem, 16, Form.Re, Form.Ix), // 772: m68k_op_movem_16_re_ix
        new(Operation.Movem, 16, Form.Re, Form.Aw), // 773: m68k_op_movem_16_re_aw
        new(Operation.Movem, 16, Form.Re, Form.Al), // 774: m68k_op_movem_16_re_al
        new(Operation.Ext, 32), // 775: m68k_op_ext_32
        new(Operation.Movem, 32, Form.Re, Form.Ai), // 776: m68k_op_movem_32_re_ai
        new(Operation.Movem, 32, Form.Re, Form.Pd), // 777: m68k_op_movem_32_re_pd
        new(Operation.Movem, 32, Form.Re, Form.Di), // 778: m68k_op_movem_32_re_di
        new(Operation.Movem, 32, Form.Re, Form.Ix), // 779: m68k_op_movem_32_re_ix
        new(Operation.Movem, 32, Form.Re, Form.Aw), // 780: m68k_op_movem_32_re_aw
        new(Operation.Movem, 32, Form.Re, Form.Al), // 781: m68k_op_movem_32_re_al
        new(Operation.Tst, 8, Form.D), // 782: m68k_op_tst_8_d
        new(Operation.Tst, 8, Form.Ai), // 783: m68k_op_tst_8_ai
        new(Operation.Tst, 8, Form.Pi), // 784: m68k_op_tst_8_pi
        new(Operation.Tst, 8, Form.Pi7), // 785: m68k_op_tst_8_pi7
        new(Operation.Tst, 8, Form.Pd), // 786: m68k_op_tst_8_pd
        new(Operation.Tst, 8, Form.Pd7), // 787: m68k_op_tst_8_pd7
        new(Operation.Tst, 8, Form.Di), // 788: m68k_op_tst_8_di
        new(Operation.Tst, 8, Form.Ix), // 789: m68k_op_tst_8_ix
        new(Operation.Tst, 8, Form.Aw), // 790: m68k_op_tst_8_aw
        new(Operation.Tst, 8, Form.Al), // 791: m68k_op_tst_8_al
        new(Operation.Tst, 16, Form.D), // 792: m68k_op_tst_16_d
        new(Operation.Tst, 16, Form.Ai), // 793: m68k_op_tst_16_ai
        new(Operation.Tst, 16, Form.Pi), // 794: m68k_op_tst_16_pi
        new(Operation.Tst, 16, Form.Pd), // 795: m68k_op_tst_16_pd
        new(Operation.Tst, 16, Form.Di), // 796: m68k_op_tst_16_di
        new(Operation.Tst, 16, Form.Ix), // 797: m68k_op_tst_16_ix
        new(Operation.Tst, 16, Form.Aw), // 798: m68k_op_tst_16_aw
        new(Operation.Tst, 16, Form.Al), // 799: m68k_op_tst_16_al
        new(Operation.Tst, 32, Form.D), // 800: m68k_op_tst_32_d
        new(Operation.Tst, 32, Form.Ai), // 801: m68k_op_tst_32_ai
        new(Operation.Tst, 32, Form.Pi), // 802: m68k_op_tst_32_pi
        new(Operation.Tst, 32, Form.Pd), // 803: m68k_op_tst_32_pd
        new(Operation.Tst, 32, Form.Di), // 804: m68k_op_tst_32_di
        new(Operation.Tst, 32, Form.Ix), // 805: m68k_op_tst_32_ix
        new(Operation.Tst, 32, Form.Aw), // 806: m68k_op_tst_32_aw
        new(Operation.Tst, 32, Form.Al), // 807: m68k_op_tst_32_al
        new(Operation.Tas, 8, Form.D), // 808: m68k_op_tas_8_d
        new(Operation.Tas, 8, Form.Ai), // 809: m68k_op_tas_8_ai
        new(Operation.Tas, 8, Form.Pi), // 810: m68k_op_tas_8_pi
        new(Operation.Tas, 8, Form.Pi7), // 811: m68k_op_tas_8_pi7
        new(Operation.Tas, 8, Form.Pd), // 812: m68k_op_tas_8_pd
        new(Operation.Tas, 8, Form.Pd7), // 813: m68k_op_tas_8_pd7
        new(Operation.Tas, 8, Form.Di), // 814: m68k_op_tas_8_di
        new(Operation.Tas, 8, Form.Ix), // 815: m68k_op_tas_8_ix
        new(Operation.Tas, 8, Form.Aw), // 816: m68k_op_tas_8_aw
        new(Operation.Tas, 8, Form.Al), // 817: m68k_op_tas_8_al
        new(Operation.Movem, 16, Form.Er, Form.Ai), // 818: m68k_op_movem_16_er_ai
        new(Operation.Movem, 16, Form.Er, Form.Pi), // 819: m68k_op_movem_16_er_pi
        new(Operation.Movem, 16, Form.Er, Form.Di), // 820: m68k_op_movem_16_er_di
        new(Operation.Movem, 16, Form.Er, Form.Ix), // 821: m68k_op_movem_16_er_ix
        new(Operation.Movem, 16, Form.Er, Form.Aw), // 822: m68k_op_movem_16_er_aw
        new(Operation.Movem, 16, Form.Er, Form.Al), // 823: m68k_op_movem_16_er_al
        new(Operation.Movem, 16, Form.Er, Form.Pcdi), // 824: m68k_op_movem_16_er_pcdi
        new(Operation.Movem, 16, Form.Er, Form.Pcix), // 825: m68k_op_movem_16_er_pcix
        new(Operation.Movem, 32, Form.Er, Form.Ai), // 826: m68k_op_movem_32_er_ai
        new(Operation.Movem, 32, Form.Er, Form.Pi), // 827: m68k_op_movem_32_er_pi
        new(Operation.Movem, 32, Form.Er, Form.Di), // 828: m68k_op_movem_32_er_di
        new(Operation.Movem, 32, Form.Er, Form.Ix), // 829: m68k_op_movem_32_er_ix
        new(Operation.Movem, 32, Form.Er, Form.Aw), // 830: m68k_op_movem_32_er_aw
        new(Operation.Movem, 32, Form.Er, Form.Al), // 831: m68k_op_movem_32_er_al
        new(Operation.Movem, 32, Form.Er, Form.Pcdi), // 832: m68k_op_movem_32_er_pcdi
        new(Operation.Movem, 32, Form.Er, Form.Pcix), // 833: m68k_op_movem_32_er_pcix
        new(Operation.Trap, 0), // 834: m68k_op_trap
        new(Operation.Link, 16), // 835: m68k_op_link_16
        new(Operation.Link, 16, Form.A7), // 836: m68k_op_link_16_a7
        new(Operation.Unlk, 32), // 837: m68k_op_unlk_32
        new(Operation.Unlk, 32, Form.A7), // 838: m68k_op_unlk_32_a7
        new(Operation.Move, 32, Form.Tou), // 839: m68k_op_move_32_tou
        new(Operation.Move, 32, Form.Fru), // 840: m68k_op_move_32_fru
        new(Operation.Reset, 0), // 841: m68k_op_reset
        new(Operation.Nop, 0), // 842: m68k_op_nop
        new(Operation.Stop, 0), // 843: m68k_op_stop
        new(Operation.Rte, 32), // 844: m68k_op_rte_32
        new(Operation.Rts, 32), // 845: m68k_op_rts_32
        new(Operation.Trapv, 0), // 846: m68k_op_trapv
        new(Operation.Rtr, 32), // 847: m68k_op_rtr_32
        new(Operation.Jsr, 32, Form.Ai), // 848: m68k_op_jsr_32_ai
        new(Operation.Jsr, 32, Form.Di), // 849: m68k_op_jsr_32_di
        new(Operation.Jsr, 32, Form.Ix), // 850: m68k_op_jsr_32_ix
        new(Operation.Jsr, 32, Form.Aw), // 851: m68k_op_jsr_32_aw
        new(Operation.Jsr, 32, Form.Al), // 852: m68k_op_jsr_32_al
        new(Operation.Jsr, 32, Form.Pcdi), // 853: m68k_op_jsr_32_pcdi
        new(Operation.Jsr, 32, Form.Pcix), // 854: m68k_op_jsr_32_pcix
        new(Operation.Jmp, 32, Form.Ai), // 855: m68k_op_jmp_32_ai
        new(Operation.Jmp, 32, Form.Di), // 856: m68k_op_jmp_32_di
        new(Operation.Jmp, 32, Form.Ix), // 857: m68k_op_jmp_32_ix
        new(Operation.Jmp, 32, Form.Aw), // 858: m68k_op_jmp_32_aw
        new(Operation.Jmp, 32, Form.Al), // 859: m68k_op_jmp_32_al
        new(Operation.Jmp, 32, Form.Pcdi), // 860: m68k_op_jmp_32_pcdi
        new(Operation.Jmp, 32, Form.Pcix), // 861: m68k_op_jmp_32_pcix
        new(Operation.Addq, 8, Form.D), // 862: m68k_op_addq_8_d
        new(Operation.Addq, 8, Form.Ai), // 863: m68k_op_addq_8_ai
        new(Operation.Addq, 8, Form.Pi), // 864: m68k_op_addq_8_pi
        new(Operation.Addq, 8, Form.Pi7), // 865: m68k_op_addq_8_pi7
        new(Operation.Addq, 8, Form.Pd), // 866: m68k_op_addq_8_pd
        new(Operation.Addq, 8, Form.Pd7), // 867: m68k_op_addq_8_pd7
        new(Operation.Addq, 8, Form.Di), // 868: m68k_op_addq_8_di
        new(Operation.Addq, 8, Form.Ix), // 869: m68k_op_addq_8_ix
        new(Operation.Addq, 8, Form.Aw), // 870: m68k_op_addq_8_aw
        new(Operation.Addq, 8, Form.Al), // 871: m68k_op_addq_8_al
        new(Operation.Addq, 16, Form.D), // 872: m68k_op_addq_16_d
        new(Operation.Addq, 16, Form.A), // 873: m68k_op_addq_16_a
        new(Operation.Addq, 16, Form.Ai), // 874: m68k_op_addq_16_ai
        new(Operation.Addq, 16, Form.Pi), // 875: m68k_op_addq_16_pi
        new(Operation.Addq, 16, Form.Pd), // 876: m68k_op_addq_16_pd
        new(Operation.Addq, 16, Form.Di), // 877: m68k_op_addq_16_di
        new(Operation.Addq, 16, Form.Ix), // 878: m68k_op_addq_16_ix
        new(Operation.Addq, 16, Form.Aw), // 879: m68k_op_addq_16_aw
        new(Operation.Addq, 16, Form.Al), // 880: m68k_op_addq_16_al
        new(Operation.Addq, 32, Form.D), // 881: m68k_op_addq_32_d
        new(Operation.Addq, 32, Form.A), // 882: m68k_op_addq_32_a
        new(Operation.Addq, 32, Form.Ai), // 883: m68k_op_addq_32_ai
        new(Operation.Addq, 32, Form.Pi), // 884: m68k_op_addq_32_pi
        new(Operation.Addq, 32, Form.Pd), // 885: m68k_op_addq_32_pd
        new(Operation.Addq, 32, Form.Di), // 886: m68k_op_addq_32_di
        new(Operation.Addq, 32, Form.Ix), // 887: m68k_op_addq_32_ix
        new(Operation.Addq, 32, Form.Aw), // 888: m68k_op_addq_32_aw
        new(Operation.Addq, 32, Form.Al), // 889: m68k_op_addq_32_al
        new(Operation.St, 8, Form.D), // 890: m68k_op_st_8_d
        new(Operation.Dbt, 16), // 891: m68k_op_dbt_16
        new(Operation.St, 8, Form.Ai), // 892: m68k_op_st_8_ai
        new(Operation.St, 8, Form.Pi), // 893: m68k_op_st_8_pi
        new(Operation.St, 8, Form.Pi7), // 894: m68k_op_st_8_pi7
        new(Operation.St, 8, Form.Pd), // 895: m68k_op_st_8_pd
        new(Operation.St, 8, Form.Pd7), // 896: m68k_op_st_8_pd7
        new(Operation.St, 8, Form.Di), // 897: m68k_op_st_8_di
        new(Operation.St, 8, Form.Ix), // 898: m68k_op_st_8_ix
        new(Operation.St, 8, Form.Aw), // 899: m68k_op_st_8_aw
        new(Operation.St, 8, Form.Al), // 900: m68k_op_st_8_al
        new(Operation.Subq, 8, Form.D), // 901: m68k_op_subq_8_d
        new(Operation.Subq, 8, Form.Ai), // 902: m68k_op_subq_8_ai
        new(Operation.Subq, 8, Form.Pi), // 903: m68k_op_subq_8_pi
        new(Operation.Subq, 8, Form.Pi7), // 904: m68k_op_subq_8_pi7
        new(Operation.Subq, 8, Form.Pd), // 905: m68k_op_subq_8_pd
        new(Operation.Subq, 8, Form.Pd7), // 906: m68k_op_subq_8_pd7
        new(Operation.Subq, 8, Form.Di), // 907: m68k_op_subq_8_di
        new(Operation.Subq, 8, Form.Ix), // 908: m68k_op_subq_8_ix
        new(Operation.Subq, 8, Form.Aw), // 909: m68k_op_subq_8_aw
        new(Operation.Subq, 8, Form.Al), // 910: m68k_op_subq_8_al
        new(Operation.Subq, 16, Form.D), // 911: m68k_op_subq_16_d
        new(Operation.Subq, 16, Form.A), // 912: m68k_op_subq_16_a
        new(Operation.Subq, 16, Form.Ai), // 913: m68k_op_subq_16_ai
        new(Operation.Subq, 16, Form.Pi), // 914: m68k_op_subq_16_pi
        new(Operation.Subq, 16, Form.Pd), // 915: m68k_op_subq_16_pd
        new(Operation.Subq, 16, Form.Di), // 916: m68k_op_subq_16_di
        new(Operation.Subq, 16, Form.Ix), // 917: m68k_op_subq_16_ix
        new(Operation.Subq, 16, Form.Aw), // 918: m68k_op_subq_16_aw
        new(Operation.Subq, 16, Form.Al), // 919: m68k_op_subq_16_al
        new(Operation.Subq, 32, Form.D), // 920: m68k_op_subq_32_d
        new(Operation.Subq, 32, Form.A), // 921: m68k_op_subq_32_a
        new(Operation.Subq, 32, Form.Ai), // 922: m68k_op_subq_32_ai
        new(Operation.Subq, 32, Form.Pi), // 923: m68k_op_subq_32_pi
        new(Operation.Subq, 32, Form.Pd), // 924: m68k_op_subq_32_pd
        new(Operation.Subq, 32, Form.Di), // 925: m68k_op_subq_32_di
        new(Operation.Subq, 32, Form.Ix), // 926: m68k_op_subq_32_ix
        new(Operation.Subq, 32, Form.Aw), // 927: m68k_op_subq_32_aw
        new(Operation.Subq, 32, Form.Al), // 928: m68k_op_subq_32_al
        new(Operation.Sf, 8, Form.D), // 929: m68k_op_sf_8_d
        new(Operation.Dbf, 16), // 930: m68k_op_dbf_16
        new(Operation.Sf, 8, Form.Ai), // 931: m68k_op_sf_8_ai
        new(Operation.Sf, 8, Form.Pi), // 932: m68k_op_sf_8_pi
        new(Operation.Sf, 8, Form.Pi7), // 933: m68k_op_sf_8_pi7
        new(Operation.Sf, 8, Form.Pd), // 934: m68k_op_sf_8_pd
        new(Operation.Sf, 8, Form.Pd7), // 935: m68k_op_sf_8_pd7
        new(Operation.Sf, 8, Form.Di), // 936: m68k_op_sf_8_di
        new(Operation.Sf, 8, Form.Ix), // 937: m68k_op_sf_8_ix
        new(Operation.Sf, 8, Form.Aw), // 938: m68k_op_sf_8_aw
        new(Operation.Sf, 8, Form.Al), // 939: m68k_op_sf_8_al
        new(Operation.Shi, 8, Form.D), // 940: m68k_op_shi_8_d
        new(Operation.Dbhi, 16), // 941: m68k_op_dbhi_16
        new(Operation.Shi, 8, Form.Ai), // 942: m68k_op_shi_8_ai
        new(Operation.Shi, 8, Form.Pi), // 943: m68k_op_shi_8_pi
        new(Operation.Shi, 8, Form.Pi7), // 944: m68k_op_shi_8_pi7
        new(Operation.Shi, 8, Form.Pd), // 945: m68k_op_shi_8_pd
        new(Operation.Shi, 8, Form.Pd7), // 946: m68k_op_shi_8_pd7
        new(Operation.Shi, 8, Form.Di), // 947: m68k_op_shi_8_di
        new(Operation.Shi, 8, Form.Ix), // 948: m68k_op_shi_8_ix
        new(Operation.Shi, 8, Form.Aw), // 949: m68k_op_shi_8_aw
        new(Operation.Shi, 8, Form.Al), // 950: m68k_op_shi_8_al
        new(Operation.Sls, 8, Form.D), // 951: m68k_op_sls_8_d
        new(Operation.Dbls, 16), // 952: m68k_op_dbls_16
        new(Operation.Sls, 8, Form.Ai), // 953: m68k_op_sls_8_ai
        new(Operation.Sls, 8, Form.Pi), // 954: m68k_op_sls_8_pi
        new(Operation.Sls, 8, Form.Pi7), // 955: m68k_op_sls_8_pi7
        new(Operation.Sls, 8, Form.Pd), // 956: m68k_op_sls_8_pd
        new(Operation.Sls, 8, Form.Pd7), // 957: m68k_op_sls_8_pd7
        new(Operation.Sls, 8, Form.Di), // 958: m68k_op_sls_8_di
        new(Operation.Sls, 8, Form.Ix), // 959: m68k_op_sls_8_ix
        new(Operation.Sls, 8, Form.Aw), // 960: m68k_op_sls_8_aw
        new(Operation.Sls, 8, Form.Al), // 961: m68k_op_sls_8_al
        new(Operation.Scc, 8, Form.D), // 962: m68k_op_scc_8_d
        new(Operation.Dbcc, 16), // 963: m68k_op_dbcc_16
        new(Operation.Scc, 8, Form.Ai), // 964: m68k_op_scc_8_ai
        new(Operation.Scc, 8, Form.Pi), // 965: m68k_op_scc_8_pi
        new(Operation.Scc, 8, Form.Pi7), // 966: m68k_op_scc_8_pi7
        new(Operation.Scc, 8, Form.Pd), // 967: m68k_op_scc_8_pd
        new(Operation.Scc, 8, Form.Pd7), // 968: m68k_op_scc_8_pd7
        new(Operation.Scc, 8, Form.Di), // 969: m68k_op_scc_8_di
        new(Operation.Scc, 8, Form.Ix), // 970: m68k_op_scc_8_ix
        new(Operation.Scc, 8, Form.Aw), // 971: m68k_op_scc_8_aw
        new(Operation.Scc, 8, Form.Al), // 972: m68k_op_scc_8_al
        new(Operation.Scs, 8, Form.D), // 973: m68k_op_scs_8_d
        new(Operation.Dbcs, 16), // 974: m68k_op_dbcs_16
        new(Operation.Scs, 8, Form.Ai), // 975: m68k_op_scs_8_ai
        new(Operation.Scs, 8, Form.Pi), // 976: m68k_op_scs_8_pi
        new(Operation.Scs, 8, Form.Pi7), // 977: m68k_op_scs_8_pi7
        new(Operation.Scs, 8, Form.Pd), // 978: m68k_op_scs_8_pd
        new(Operation.Scs, 8, Form.Pd7), // 979: m68k_op_scs_8_pd7
        new(Operation.Scs, 8, Form.Di), // 980: m68k_op_scs_8_di
        new(Operation.Scs, 8, Form.Ix), // 981: m68k_op_scs_8_ix
        new(Operation.Scs, 8, Form.Aw), // 982: m68k_op_scs_8_aw
        new(Operation.Scs, 8, Form.Al), // 983: m68k_op_scs_8_al
        new(Operation.Sne, 8, Form.D), // 984: m68k_op_sne_8_d
        new(Operation.Dbne, 16), // 985: m68k_op_dbne_16
        new(Operation.Sne, 8, Form.Ai), // 986: m68k_op_sne_8_ai
        new(Operation.Sne, 8, Form.Pi), // 987: m68k_op_sne_8_pi
        new(Operation.Sne, 8, Form.Pi7), // 988: m68k_op_sne_8_pi7
        new(Operation.Sne, 8, Form.Pd), // 989: m68k_op_sne_8_pd
        new(Operation.Sne, 8, Form.Pd7), // 990: m68k_op_sne_8_pd7
        new(Operation.Sne, 8, Form.Di), // 991: m68k_op_sne_8_di
        new(Operation.Sne, 8, Form.Ix), // 992: m68k_op_sne_8_ix
        new(Operation.Sne, 8, Form.Aw), // 993: m68k_op_sne_8_aw
        new(Operation.Sne, 8, Form.Al), // 994: m68k_op_sne_8_al
        new(Operation.Seq, 8, Form.D), // 995: m68k_op_seq_8_d
        new(Operation.Dbeq, 16), // 996: m68k_op_dbeq_16
        new(Operation.Seq, 8, Form.Ai), // 997: m68k_op_seq_8_ai
        new(Operation.Seq, 8, Form.Pi), // 998: m68k_op_seq_8_pi
        new(Operation.Seq, 8, Form.Pi7), // 999: m68k_op_seq_8_pi7
        new(Operation.Seq, 8, Form.Pd), // 1000: m68k_op_seq_8_pd
        new(Operation.Seq, 8, Form.Pd7), // 1001: m68k_op_seq_8_pd7
        new(Operation.Seq, 8, Form.Di), // 1002: m68k_op_seq_8_di
        new(Operation.Seq, 8, Form.Ix), // 1003: m68k_op_seq_8_ix
        new(Operation.Seq, 8, Form.Aw), // 1004: m68k_op_seq_8_aw
        new(Operation.Seq, 8, Form.Al), // 1005: m68k_op_seq_8_al
        new(Operation.Svc, 8, Form.D), // 1006: m68k_op_svc_8_d
        new(Operation.Dbvc, 16), // 1007: m68k_op_dbvc_16
        new(Operation.Svc, 8, Form.Ai), // 1008: m68k_op_svc_8_ai
        new(Operation.Svc, 8, Form.Pi), // 1009: m68k_op_svc_8_pi
        new(Operation.Svc, 8, Form.Pi7), // 1010: m68k_op_svc_8_pi7
        new(Operation.Svc, 8, Form.Pd), // 1011: m68k_op_svc_8_pd
        new(Operation.Svc, 8, Form.Pd7), // 1012: m68k_op_svc_8_pd7
        new(Operation.Svc, 8, Form.Di), // 1013: m68k_op_svc_8_di
        new(Operation.Svc, 8, Form.Ix), // 1014: m68k_op_svc_8_ix
        new(Operation.Svc, 8, Form.Aw), // 1015: m68k_op_svc_8_aw
        new(Operation.Svc, 8, Form.Al), // 1016: m68k_op_svc_8_al
        new(Operation.Svs, 8, Form.D), // 1017: m68k_op_svs_8_d
        new(Operation.Dbvs, 16), // 1018: m68k_op_dbvs_16
        new(Operation.Svs, 8, Form.Ai), // 1019: m68k_op_svs_8_ai
        new(Operation.Svs, 8, Form.Pi), // 1020: m68k_op_svs_8_pi
        new(Operation.Svs, 8, Form.Pi7), // 1021: m68k_op_svs_8_pi7
        new(Operation.Svs, 8, Form.Pd), // 1022: m68k_op_svs_8_pd
        new(Operation.Svs, 8, Form.Pd7), // 1023: m68k_op_svs_8_pd7
        new(Operation.Svs, 8, Form.Di), // 1024: m68k_op_svs_8_di
        new(Operation.Svs, 8, Form.Ix), // 1025: m68k_op_svs_8_ix
        new(Operation.Svs, 8, Form.Aw), // 1026: m68k_op_svs_8_aw
        new(Operation.Svs, 8, Form.Al), // 1027: m68k_op_svs_8_al
        new(Operation.Spl, 8, Form.D), // 1028: m68k_op_spl_8_d
        new(Operation.Dbpl, 16), // 1029: m68k_op_dbpl_16
        new(Operation.Spl, 8, Form.Ai), // 1030: m68k_op_spl_8_ai
        new(Operation.Spl, 8, Form.Pi), // 1031: m68k_op_spl_8_pi
        new(Operation.Spl, 8, Form.Pi7), // 1032: m68k_op_spl_8_pi7
        new(Operation.Spl, 8, Form.Pd), // 1033: m68k_op_spl_8_pd
        new(Operation.Spl, 8, Form.Pd7), // 1034: m68k_op_spl_8_pd7
        new(Operation.Spl, 8, Form.Di), // 1035: m68k_op_spl_8_di
        new(Operation.Spl, 8, Form.Ix), // 1036: m68k_op_spl_8_ix
        new(Operation.Spl, 8, Form.Aw), // 1037: m68k_op_spl_8_aw
        new(Operation.Spl, 8, Form.Al), // 1038: m68k_op_spl_8_al
        new(Operation.Smi, 8, Form.D), // 1039: m68k_op_smi_8_d
        new(Operation.Dbmi, 16), // 1040: m68k_op_dbmi_16
        new(Operation.Smi, 8, Form.Ai), // 1041: m68k_op_smi_8_ai
        new(Operation.Smi, 8, Form.Pi), // 1042: m68k_op_smi_8_pi
        new(Operation.Smi, 8, Form.Pi7), // 1043: m68k_op_smi_8_pi7
        new(Operation.Smi, 8, Form.Pd), // 1044: m68k_op_smi_8_pd
        new(Operation.Smi, 8, Form.Pd7), // 1045: m68k_op_smi_8_pd7
        new(Operation.Smi, 8, Form.Di), // 1046: m68k_op_smi_8_di
        new(Operation.Smi, 8, Form.Ix), // 1047: m68k_op_smi_8_ix
        new(Operation.Smi, 8, Form.Aw), // 1048: m68k_op_smi_8_aw
        new(Operation.Smi, 8, Form.Al), // 1049: m68k_op_smi_8_al
        new(Operation.Sge, 8, Form.D), // 1050: m68k_op_sge_8_d
        new(Operation.Dbge, 16), // 1051: m68k_op_dbge_16
        new(Operation.Sge, 8, Form.Ai), // 1052: m68k_op_sge_8_ai
        new(Operation.Sge, 8, Form.Pi), // 1053: m68k_op_sge_8_pi
        new(Operation.Sge, 8, Form.Pi7), // 1054: m68k_op_sge_8_pi7
        new(Operation.Sge, 8, Form.Pd), // 1055: m68k_op_sge_8_pd
        new(Operation.Sge, 8, Form.Pd7), // 1056: m68k_op_sge_8_pd7
        new(Operation.Sge, 8, Form.Di), // 1057: m68k_op_sge_8_di
        new(Operation.Sge, 8, Form.Ix), // 1058: m68k_op_sge_8_ix
        new(Operation.Sge, 8, Form.Aw), // 1059: m68k_op_sge_8_aw
        new(Operation.Sge, 8, Form.Al), // 1060: m68k_op_sge_8_al
        new(Operation.Slt, 8, Form.D), // 1061: m68k_op_slt_8_d
        new(Operation.Dblt, 16), // 1062: m68k_op_dblt_16
        new(Operation.Slt, 8, Form.Ai), // 1063: m68k_op_slt_8_ai
        new(Operation.Slt, 8, Form.Pi), // 1064: m68k_op_slt_8_pi
        new(Operation.Slt, 8, Form.Pi7), // 1065: m68k_op_slt_8_pi7
        new(Operation.Slt, 8, Form.Pd), // 1066: m68k_op_slt_8_pd
        new(Operation.Slt, 8, Form.Pd7), // 1067: m68k_op_slt_8_pd7
        new(Operation.Slt, 8, Form.Di), // 1068: m68k_op_slt_8_di
        new(Operation.Slt, 8, Form.Ix), // 1069: m68k_op_slt_8_ix
        new(Operation.Slt, 8, Form.Aw), // 1070: m68k_op_slt_8_aw
        new(Operation.Slt, 8, Form.Al), // 1071: m68k_op_slt_8_al
        new(Operation.Sgt, 8, Form.D), // 1072: m68k_op_sgt_8_d
        new(Operation.Dbgt, 16), // 1073: m68k_op_dbgt_16
        new(Operation.Sgt, 8, Form.Ai), // 1074: m68k_op_sgt_8_ai
        new(Operation.Sgt, 8, Form.Pi), // 1075: m68k_op_sgt_8_pi
        new(Operation.Sgt, 8, Form.Pi7), // 1076: m68k_op_sgt_8_pi7
        new(Operation.Sgt, 8, Form.Pd), // 1077: m68k_op_sgt_8_pd
        new(Operation.Sgt, 8, Form.Pd7), // 1078: m68k_op_sgt_8_pd7
        new(Operation.Sgt, 8, Form.Di), // 1079: m68k_op_sgt_8_di
        new(Operation.Sgt, 8, Form.Ix), // 1080: m68k_op_sgt_8_ix
        new(Operation.Sgt, 8, Form.Aw), // 1081: m68k_op_sgt_8_aw
        new(Operation.Sgt, 8, Form.Al), // 1082: m68k_op_sgt_8_al
        new(Operation.Sle, 8, Form.D), // 1083: m68k_op_sle_8_d
        new(Operation.Dble, 16), // 1084: m68k_op_dble_16
        new(Operation.Sle, 8, Form.Ai), // 1085: m68k_op_sle_8_ai
        new(Operation.Sle, 8, Form.Pi), // 1086: m68k_op_sle_8_pi
        new(Operation.Sle, 8, Form.Pi7), // 1087: m68k_op_sle_8_pi7
        new(Operation.Sle, 8, Form.Pd), // 1088: m68k_op_sle_8_pd
        new(Operation.Sle, 8, Form.Pd7), // 1089: m68k_op_sle_8_pd7
        new(Operation.Sle, 8, Form.Di), // 1090: m68k_op_sle_8_di
        new(Operation.Sle, 8, Form.Ix), // 1091: m68k_op_sle_8_ix
        new(Operation.Sle, 8, Form.Aw), // 1092: m68k_op_sle_8_aw
        new(Operation.Sle, 8, Form.Al), // 1093: m68k_op_sle_8_al
        new(Operation.Bra, 16), // 1094: m68k_op_bra_16
        new(Operation.Bra, 8), // 1095: m68k_op_bra_8
        new(Operation.Bra, 32), // 1096: m68k_op_bra_32
        new(Operation.Bsr, 16), // 1097: m68k_op_bsr_16
        new(Operation.Bsr, 8), // 1098: m68k_op_bsr_8
        new(Operation.Bsr, 32), // 1099: m68k_op_bsr_32
        new(Operation.Bhi, 16), // 1100: m68k_op_bhi_16
        new(Operation.Bhi, 8), // 1101: m68k_op_bhi_8
        new(Operation.Bhi, 32), // 1102: m68k_op_bhi_32
        new(Operation.Bls, 16), // 1103: m68k_op_bls_16
        new(Operation.Bls, 8), // 1104: m68k_op_bls_8
        new(Operation.Bls, 32), // 1105: m68k_op_bls_32
        new(Operation.Bcc, 16), // 1106: m68k_op_bcc_16
        new(Operation.Bcc, 8), // 1107: m68k_op_bcc_8
        new(Operation.Bcc, 32), // 1108: m68k_op_bcc_32
        new(Operation.Bcs, 16), // 1109: m68k_op_bcs_16
        new(Operation.Bcs, 8), // 1110: m68k_op_bcs_8
        new(Operation.Bcs, 32), // 1111: m68k_op_bcs_32
        new(Operation.Bne, 16), // 1112: m68k_op_bne_16
        new(Operation.Bne, 8), // 1113: m68k_op_bne_8
        new(Operation.Bne, 32), // 1114: m68k_op_bne_32
        new(Operation.Beq, 16), // 1115: m68k_op_beq_16
        new(Operation.Beq, 8), // 1116: m68k_op_beq_8
        new(Operation.Beq, 32), // 1117: m68k_op_beq_32
        new(Operation.Bvc, 16), // 1118: m68k_op_bvc_16
        new(Operation.Bvc, 8), // 1119: m68k_op_bvc_8
        new(Operation.Bvc, 32), // 1120: m68k_op_bvc_32
        new(Operation.Bvs, 16), // 1121: m68k_op_bvs_16
        new(Operation.Bvs, 8), // 1122: m68k_op_bvs_8
        new(Operation.Bvs, 32), // 1123: m68k_op_bvs_32
        new(Operation.Bpl, 16), // 1124: m68k_op_bpl_16
        new(Operation.Bpl, 8), // 1125: m68k_op_bpl_8
        new(Operation.Bpl, 32), // 1126: m68k_op_bpl_32
        new(Operation.Bmi, 16), // 1127: m68k_op_bmi_16
        new(Operation.Bmi, 8), // 1128: m68k_op_bmi_8
        new(Operation.Bmi, 32), // 1129: m68k_op_bmi_32
        new(Operation.Bge, 16), // 1130: m68k_op_bge_16
        new(Operation.Bge, 8), // 1131: m68k_op_bge_8
        new(Operation.Bge, 32), // 1132: m68k_op_bge_32
        new(Operation.Blt, 16), // 1133: m68k_op_blt_16
        new(Operation.Blt, 8), // 1134: m68k_op_blt_8
        new(Operation.Blt, 32), // 1135: m68k_op_blt_32
        new(Operation.Bgt, 16), // 1136: m68k_op_bgt_16
        new(Operation.Bgt, 8), // 1137: m68k_op_bgt_8
        new(Operation.Bgt, 32), // 1138: m68k_op_bgt_32
        new(Operation.Ble, 16), // 1139: m68k_op_ble_16
        new(Operation.Ble, 8), // 1140: m68k_op_ble_8
        new(Operation.Ble, 32), // 1141: m68k_op_ble_32
        new(Operation.Moveq, 32), // 1142: m68k_op_moveq_32
        new(Operation.Or, 8, Form.Er, Form.D), // 1143: m68k_op_or_8_er_d
        new(Operation.Or, 8, Form.Er, Form.Ai), // 1144: m68k_op_or_8_er_ai
        new(Operation.Or, 8, Form.Er, Form.Pi), // 1145: m68k_op_or_8_er_pi
        new(Operation.Or, 8, Form.Er, Form.Pi7), // 1146: m68k_op_or_8_er_pi7
        new(Operation.Or, 8, Form.Er, Form.Pd), // 1147: m68k_op_or_8_er_pd
        new(Operation.Or, 8, Form.Er, Form.Pd7), // 1148: m68k_op_or_8_er_pd7
        new(Operation.Or, 8, Form.Er, Form.Di), // 1149: m68k_op_or_8_er_di
        new(Operation.Or, 8, Form.Er, Form.Ix), // 1150: m68k_op_or_8_er_ix
        new(Operation.Or, 8, Form.Er, Form.Aw), // 1151: m68k_op_or_8_er_aw
        new(Operation.Or, 8, Form.Er, Form.Al), // 1152: m68k_op_or_8_er_al
        new(Operation.Or, 8, Form.Er, Form.Pcdi), // 1153: m68k_op_or_8_er_pcdi
        new(Operation.Or, 8, Form.Er, Form.Pcix), // 1154: m68k_op_or_8_er_pcix
        new(Operation.Or, 8, Form.Er, Form.I), // 1155: m68k_op_or_8_er_i
        new(Operation.Or, 16, Form.Er, Form.D), // 1156: m68k_op_or_16_er_d
        new(Operation.Or, 16, Form.Er, Form.Ai), // 1157: m68k_op_or_16_er_ai
        new(Operation.Or, 16, Form.Er, Form.Pi), // 1158: m68k_op_or_16_er_pi
        new(Operation.Or, 16, Form.Er, Form.Pd), // 1159: m68k_op_or_16_er_pd
        new(Operation.Or, 16, Form.Er, Form.Di), // 1160: m68k_op_or_16_er_di
        new(Operation.Or, 16, Form.Er, Form.Ix), // 1161: m68k_op_or_16_er_ix
        new(Operation.Or, 16, Form.Er, Form.Aw), // 1162: m68k_op_or_16_er_aw
        new(Operation.Or, 16, Form.Er, Form.Al), // 1163: m68k_op_or_16_er_al
        new(Operation.Or, 16, Form.Er, Form.Pcdi), // 1164: m68k_op_or_16_er_pcdi
        new(Operation.Or, 16, Form.Er, Form.Pcix), // 1165: m68k_op_or_16_er_pcix
        new(Operation.Or, 16, Form.Er, Form.I), // 1166: m68k_op_or_16_er_i
        new(Operation.Or, 32, Form.Er, Form.D), // 1167: m68k_op_or_32_er_d
        new(Operation.Or, 32, Form.Er, Form.Ai), // 1168: m68k_op_or_32_er_ai
        new(Operation.Or, 32, Form.Er, Form.Pi), // 1169: m68k_op_or_32_er_pi
        new(Operation.Or, 32, Form.Er, Form.Pd), // 1170: m68k_op_or_32_er_pd
        new(Operation.Or, 32, Form.Er, Form.Di), // 1171: m68k_op_or_32_er_di
        new(Operation.Or, 32, Form.Er, Form.Ix), // 1172: m68k_op_or_32_er_ix
        new(Operation.Or, 32, Form.Er, Form.Aw), // 1173: m68k_op_or_32_er_aw
        new(Operation.Or, 32, Form.Er, Form.Al), // 1174: m68k_op_or_32_er_al
        new(Operation.Or, 32, Form.Er, Form.Pcdi), // 1175: m68k_op_or_32_er_pcdi
        new(Operation.Or, 32, Form.Er, Form.Pcix), // 1176: m68k_op_or_32_er_pcix
        new(Operation.Or, 32, Form.Er, Form.I), // 1177: m68k_op_or_32_er_i
        new(Operation.Divu, 16, Form.D), // 1178: m68k_op_divu_16_d
        new(Operation.Divu, 16, Form.Ai), // 1179: m68k_op_divu_16_ai
        new(Operation.Divu, 16, Form.Pi), // 1180: m68k_op_divu_16_pi
        new(Operation.Divu, 16, Form.Pd), // 1181: m68k_op_divu_16_pd
        new(Operation.Divu, 16, Form.Di), // 1182: m68k_op_divu_16_di
        new(Operation.Divu, 16, Form.Ix), // 1183: m68k_op_divu_16_ix
        new(Operation.Divu, 16, Form.Aw), // 1184: m68k_op_divu_16_aw
        new(Operation.Divu, 16, Form.Al), // 1185: m68k_op_divu_16_al
        new(Operation.Divu, 16, Form.Pcdi), // 1186: m68k_op_divu_16_pcdi
        new(Operation.Divu, 16, Form.Pcix), // 1187: m68k_op_divu_16_pcix
        new(Operation.Divu, 16, Form.I), // 1188: m68k_op_divu_16_i
        new(Operation.Sbcd, 8, Form.Rr), // 1189: m68k_op_sbcd_8_rr
        new(Operation.Sbcd, 8, Form.Mm), // 1190: m68k_op_sbcd_8_mm
        new(Operation.Sbcd, 8, Form.Mm, Form.Ay7), // 1191: m68k_op_sbcd_8_mm_ay7
        new(Operation.Or, 8, Form.Re, Form.Ai), // 1192: m68k_op_or_8_re_ai
        new(Operation.Or, 8, Form.Re, Form.Pi), // 1193: m68k_op_or_8_re_pi
        new(Operation.Or, 8, Form.Re, Form.Pi7), // 1194: m68k_op_or_8_re_pi7
        new(Operation.Or, 8, Form.Re, Form.Pd), // 1195: m68k_op_or_8_re_pd
        new(Operation.Or, 8, Form.Re, Form.Pd7), // 1196: m68k_op_or_8_re_pd7
        new(Operation.Or, 8, Form.Re, Form.Di), // 1197: m68k_op_or_8_re_di
        new(Operation.Or, 8, Form.Re, Form.Ix), // 1198: m68k_op_or_8_re_ix
        new(Operation.Or, 8, Form.Re, Form.Aw), // 1199: m68k_op_or_8_re_aw
        new(Operation.Or, 8, Form.Re, Form.Al), // 1200: m68k_op_or_8_re_al
        new(Operation.Or, 16, Form.Re, Form.Ai), // 1201: m68k_op_or_16_re_ai
        new(Operation.Or, 16, Form.Re, Form.Pi), // 1202: m68k_op_or_16_re_pi
        new(Operation.Or, 16, Form.Re, Form.Pd), // 1203: m68k_op_or_16_re_pd
        new(Operation.Or, 16, Form.Re, Form.Di), // 1204: m68k_op_or_16_re_di
        new(Operation.Or, 16, Form.Re, Form.Ix), // 1205: m68k_op_or_16_re_ix
        new(Operation.Or, 16, Form.Re, Form.Aw), // 1206: m68k_op_or_16_re_aw
        new(Operation.Or, 16, Form.Re, Form.Al), // 1207: m68k_op_or_16_re_al
        new(Operation.Or, 32, Form.Re, Form.Ai), // 1208: m68k_op_or_32_re_ai
        new(Operation.Or, 32, Form.Re, Form.Pi), // 1209: m68k_op_or_32_re_pi
        new(Operation.Or, 32, Form.Re, Form.Pd), // 1210: m68k_op_or_32_re_pd
        new(Operation.Or, 32, Form.Re, Form.Di), // 1211: m68k_op_or_32_re_di
        new(Operation.Or, 32, Form.Re, Form.Ix), // 1212: m68k_op_or_32_re_ix
        new(Operation.Or, 32, Form.Re, Form.Aw), // 1213: m68k_op_or_32_re_aw
        new(Operation.Or, 32, Form.Re, Form.Al), // 1214: m68k_op_or_32_re_al
        new(Operation.Divs, 16, Form.D), // 1215: m68k_op_divs_16_d
        new(Operation.Divs, 16, Form.Ai), // 1216: m68k_op_divs_16_ai
        new(Operation.Divs, 16, Form.Pi), // 1217: m68k_op_divs_16_pi
        new(Operation.Divs, 16, Form.Pd), // 1218: m68k_op_divs_16_pd
        new(Operation.Divs, 16, Form.Di), // 1219: m68k_op_divs_16_di
        new(Operation.Divs, 16, Form.Ix), // 1220: m68k_op_divs_16_ix
        new(Operation.Divs, 16, Form.Aw), // 1221: m68k_op_divs_16_aw
        new(Operation.Divs, 16, Form.Al), // 1222: m68k_op_divs_16_al
        new(Operation.Divs, 16, Form.Pcdi), // 1223: m68k_op_divs_16_pcdi
        new(Operation.Divs, 16, Form.Pcix), // 1224: m68k_op_divs_16_pcix
        new(Operation.Divs, 16, Form.I), // 1225: m68k_op_divs_16_i
        new(Operation.Sbcd, 8, Form.Mm, Form.Ax7), // 1226: m68k_op_sbcd_8_mm_ax7
        new(Operation.Sbcd, 8, Form.Mm, Form.Axy7), // 1227: m68k_op_sbcd_8_mm_axy7
        new(Operation.Sub, 8, Form.Er, Form.D), // 1228: m68k_op_sub_8_er_d
        new(Operation.Sub, 8, Form.Er, Form.Ai), // 1229: m68k_op_sub_8_er_ai
        new(Operation.Sub, 8, Form.Er, Form.Pi), // 1230: m68k_op_sub_8_er_pi
        new(Operation.Sub, 8, Form.Er, Form.Pi7), // 1231: m68k_op_sub_8_er_pi7
        new(Operation.Sub, 8, Form.Er, Form.Pd), // 1232: m68k_op_sub_8_er_pd
        new(Operation.Sub, 8, Form.Er, Form.Pd7), // 1233: m68k_op_sub_8_er_pd7
        new(Operation.Sub, 8, Form.Er, Form.Di), // 1234: m68k_op_sub_8_er_di
        new(Operation.Sub, 8, Form.Er, Form.Ix), // 1235: m68k_op_sub_8_er_ix
        new(Operation.Sub, 8, Form.Er, Form.Aw), // 1236: m68k_op_sub_8_er_aw
        new(Operation.Sub, 8, Form.Er, Form.Al), // 1237: m68k_op_sub_8_er_al
        new(Operation.Sub, 8, Form.Er, Form.Pcdi), // 1238: m68k_op_sub_8_er_pcdi
        new(Operation.Sub, 8, Form.Er, Form.Pcix), // 1239: m68k_op_sub_8_er_pcix
        new(Operation.Sub, 8, Form.Er, Form.I), // 1240: m68k_op_sub_8_er_i
        new(Operation.Sub, 16, Form.Er, Form.D), // 1241: m68k_op_sub_16_er_d
        new(Operation.Sub, 16, Form.Er, Form.A), // 1242: m68k_op_sub_16_er_a
        new(Operation.Sub, 16, Form.Er, Form.Ai), // 1243: m68k_op_sub_16_er_ai
        new(Operation.Sub, 16, Form.Er, Form.Pi), // 1244: m68k_op_sub_16_er_pi
        new(Operation.Sub, 16, Form.Er, Form.Pd), // 1245: m68k_op_sub_16_er_pd
        new(Operation.Sub, 16, Form.Er, Form.Di), // 1246: m68k_op_sub_16_er_di
        new(Operation.Sub, 16, Form.Er, Form.Ix), // 1247: m68k_op_sub_16_er_ix
        new(Operation.Sub, 16, Form.Er, Form.Aw), // 1248: m68k_op_sub_16_er_aw
        new(Operation.Sub, 16, Form.Er, Form.Al), // 1249: m68k_op_sub_16_er_al
        new(Operation.Sub, 16, Form.Er, Form.Pcdi), // 1250: m68k_op_sub_16_er_pcdi
        new(Operation.Sub, 16, Form.Er, Form.Pcix), // 1251: m68k_op_sub_16_er_pcix
        new(Operation.Sub, 16, Form.Er, Form.I), // 1252: m68k_op_sub_16_er_i
        new(Operation.Sub, 32, Form.Er, Form.D), // 1253: m68k_op_sub_32_er_d
        new(Operation.Sub, 32, Form.Er, Form.A), // 1254: m68k_op_sub_32_er_a
        new(Operation.Sub, 32, Form.Er, Form.Ai), // 1255: m68k_op_sub_32_er_ai
        new(Operation.Sub, 32, Form.Er, Form.Pi), // 1256: m68k_op_sub_32_er_pi
        new(Operation.Sub, 32, Form.Er, Form.Pd), // 1257: m68k_op_sub_32_er_pd
        new(Operation.Sub, 32, Form.Er, Form.Di), // 1258: m68k_op_sub_32_er_di
        new(Operation.Sub, 32, Form.Er, Form.Ix), // 1259: m68k_op_sub_32_er_ix
        new(Operation.Sub, 32, Form.Er, Form.Aw), // 1260: m68k_op_sub_32_er_aw
        new(Operation.Sub, 32, Form.Er, Form.Al), // 1261: m68k_op_sub_32_er_al
        new(Operation.Sub, 32, Form.Er, Form.Pcdi), // 1262: m68k_op_sub_32_er_pcdi
        new(Operation.Sub, 32, Form.Er, Form.Pcix), // 1263: m68k_op_sub_32_er_pcix
        new(Operation.Sub, 32, Form.Er, Form.I), // 1264: m68k_op_sub_32_er_i
        new(Operation.Suba, 16, Form.D), // 1265: m68k_op_suba_16_d
        new(Operation.Suba, 16, Form.A), // 1266: m68k_op_suba_16_a
        new(Operation.Suba, 16, Form.Ai), // 1267: m68k_op_suba_16_ai
        new(Operation.Suba, 16, Form.Pi), // 1268: m68k_op_suba_16_pi
        new(Operation.Suba, 16, Form.Pd), // 1269: m68k_op_suba_16_pd
        new(Operation.Suba, 16, Form.Di), // 1270: m68k_op_suba_16_di
        new(Operation.Suba, 16, Form.Ix), // 1271: m68k_op_suba_16_ix
        new(Operation.Suba, 16, Form.Aw), // 1272: m68k_op_suba_16_aw
        new(Operation.Suba, 16, Form.Al), // 1273: m68k_op_suba_16_al
        new(Operation.Suba, 16, Form.Pcdi), // 1274: m68k_op_suba_16_pcdi
        new(Operation.Suba, 16, Form.Pcix), // 1275: m68k_op_suba_16_pcix
        new(Operation.Suba, 16, Form.I), // 1276: m68k_op_suba_16_i
        new(Operation.Subx, 8, Form.Rr), // 1277: m68k_op_subx_8_rr
        new(Operation.Subx, 8, Form.Mm), // 1278: m68k_op_subx_8_mm
        new(Operation.Subx, 8, Form.Mm, Form.Ay7), // 1279: m68k_op_subx_8_mm_ay7
        new(Operation.Sub, 8, Form.Re, Form.Ai), // 1280: m68k_op_sub_8_re_ai
        new(Operation.Sub, 8, Form.Re, Form.Pi), // 1281: m68k_op_sub_8_re_pi
        new(Operation.Sub, 8, Form.Re, Form.Pi7), // 1282: m68k_op_sub_8_re_pi7
        new(Operation.Sub, 8, Form.Re, Form.Pd), // 1283: m68k_op_sub_8_re_pd
        new(Operation.Sub, 8, Form.Re, Form.Pd7), // 1284: m68k_op_sub_8_re_pd7
        new(Operation.Sub, 8, Form.Re, Form.Di), // 1285: m68k_op_sub_8_re_di
        new(Operation.Sub, 8, Form.Re, Form.Ix), // 1286: m68k_op_sub_8_re_ix
        new(Operation.Sub, 8, Form.Re, Form.Aw), // 1287: m68k_op_sub_8_re_aw
        new(Operation.Sub, 8, Form.Re, Form.Al), // 1288: m68k_op_sub_8_re_al
        new(Operation.Subx, 16, Form.Rr), // 1289: m68k_op_subx_16_rr
        new(Operation.Subx, 16, Form.Mm), // 1290: m68k_op_subx_16_mm
        new(Operation.Sub, 16, Form.Re, Form.Ai), // 1291: m68k_op_sub_16_re_ai
        new(Operation.Sub, 16, Form.Re, Form.Pi), // 1292: m68k_op_sub_16_re_pi
        new(Operation.Sub, 16, Form.Re, Form.Pd), // 1293: m68k_op_sub_16_re_pd
        new(Operation.Sub, 16, Form.Re, Form.Di), // 1294: m68k_op_sub_16_re_di
        new(Operation.Sub, 16, Form.Re, Form.Ix), // 1295: m68k_op_sub_16_re_ix
        new(Operation.Sub, 16, Form.Re, Form.Aw), // 1296: m68k_op_sub_16_re_aw
        new(Operation.Sub, 16, Form.Re, Form.Al), // 1297: m68k_op_sub_16_re_al
        new(Operation.Subx, 32, Form.Rr), // 1298: m68k_op_subx_32_rr
        new(Operation.Subx, 32, Form.Mm), // 1299: m68k_op_subx_32_mm
        new(Operation.Sub, 32, Form.Re, Form.Ai), // 1300: m68k_op_sub_32_re_ai
        new(Operation.Sub, 32, Form.Re, Form.Pi), // 1301: m68k_op_sub_32_re_pi
        new(Operation.Sub, 32, Form.Re, Form.Pd), // 1302: m68k_op_sub_32_re_pd
        new(Operation.Sub, 32, Form.Re, Form.Di), // 1303: m68k_op_sub_32_re_di
        new(Operation.Sub, 32, Form.Re, Form.Ix), // 1304: m68k_op_sub_32_re_ix
        new(Operation.Sub, 32, Form.Re, Form.Aw), // 1305: m68k_op_sub_32_re_aw
        new(Operation.Sub, 32, Form.Re, Form.Al), // 1306: m68k_op_sub_32_re_al
        new(Operation.Suba, 32, Form.D), // 1307: m68k_op_suba_32_d
        new(Operation.Suba, 32, Form.A), // 1308: m68k_op_suba_32_a
        new(Operation.Suba, 32, Form.Ai), // 1309: m68k_op_suba_32_ai
        new(Operation.Suba, 32, Form.Pi), // 1310: m68k_op_suba_32_pi
        new(Operation.Suba, 32, Form.Pd), // 1311: m68k_op_suba_32_pd
        new(Operation.Suba, 32, Form.Di), // 1312: m68k_op_suba_32_di
        new(Operation.Suba, 32, Form.Ix), // 1313: m68k_op_suba_32_ix
        new(Operation.Suba, 32, Form.Aw), // 1314: m68k_op_suba_32_aw
        new(Operation.Suba, 32, Form.Al), // 1315: m68k_op_suba_32_al
        new(Operation.Suba, 32, Form.Pcdi), // 1316: m68k_op_suba_32_pcdi
        new(Operation.Suba, 32, Form.Pcix), // 1317: m68k_op_suba_32_pcix
        new(Operation.Suba, 32, Form.I), // 1318: m68k_op_suba_32_i
        new(Operation.Subx, 8, Form.Mm, Form.Ax7), // 1319: m68k_op_subx_8_mm_ax7
        new(Operation.Subx, 8, Form.Mm, Form.Axy7), // 1320: m68k_op_subx_8_mm_axy7
        new(Operation.LineA, 0), // 1321: m68k_op_1010
        new(Operation.Cmp, 8, Form.D), // 1322: m68k_op_cmp_8_d
        new(Operation.Cmp, 8, Form.Ai), // 1323: m68k_op_cmp_8_ai
        new(Operation.Cmp, 8, Form.Pi), // 1324: m68k_op_cmp_8_pi
        new(Operation.Cmp, 8, Form.Pi7), // 1325: m68k_op_cmp_8_pi7
        new(Operation.Cmp, 8, Form.Pd), // 1326: m68k_op_cmp_8_pd
        new(Operation.Cmp, 8, Form.Pd7), // 1327: m68k_op_cmp_8_pd7
        new(Operation.Cmp, 8, Form.Di), // 1328: m68k_op_cmp_8_di
        new(Operation.Cmp, 8, Form.Ix), // 1329: m68k_op_cmp_8_ix
        new(Operation.Cmp, 8, Form.Aw), // 1330: m68k_op_cmp_8_aw
        new(Operation.Cmp, 8, Form.Al), // 1331: m68k_op_cmp_8_al
        new(Operation.Cmp, 8, Form.Pcdi), // 1332: m68k_op_cmp_8_pcdi
        new(Operation.Cmp, 8, Form.Pcix), // 1333: m68k_op_cmp_8_pcix
        new(Operation.Cmp, 8, Form.I), // 1334: m68k_op_cmp_8_i
        new(Operation.Cmp, 16, Form.D), // 1335: m68k_op_cmp_16_d
        new(Operation.Cmp, 16, Form.A), // 1336: m68k_op_cmp_16_a
        new(Operation.Cmp, 16, Form.Ai), // 1337: m68k_op_cmp_16_ai
        new(Operation.Cmp, 16, Form.Pi), // 1338: m68k_op_cmp_16_pi
        new(Operation.Cmp, 16, Form.Pd), // 1339: m68k_op_cmp_16_pd
        new(Operation.Cmp, 16, Form.Di), // 1340: m68k_op_cmp_16_di
        new(Operation.Cmp, 16, Form.Ix), // 1341: m68k_op_cmp_16_ix
        new(Operation.Cmp, 16, Form.Aw), // 1342: m68k_op_cmp_16_aw
        new(Operation.Cmp, 16, Form.Al), // 1343: m68k_op_cmp_16_al
        new(Operation.Cmp, 16, Form.Pcdi), // 1344: m68k_op_cmp_16_pcdi
        new(Operation.Cmp, 16, Form.Pcix), // 1345: m68k_op_cmp_16_pcix
        new(Operation.Cmp, 16, Form.I), // 1346: m68k_op_cmp_16_i
        new(Operation.Cmp, 32, Form.D), // 1347: m68k_op_cmp_32_d
        new(Operation.Cmp, 32, Form.A), // 1348: m68k_op_cmp_32_a
        new(Operation.Cmp, 32, Form.Ai), // 1349: m68k_op_cmp_32_ai
        new(Operation.Cmp, 32, Form.Pi), // 1350: m68k_op_cmp_32_pi
        new(Operation.Cmp, 32, Form.Pd), // 1351: m68k_op_cmp_32_pd
        new(Operation.Cmp, 32, Form.Di), // 1352: m68k_op_cmp_32_di
        new(Operation.Cmp, 32, Form.Ix), // 1353: m68k_op_cmp_32_ix
        new(Operation.Cmp, 32, Form.Aw), // 1354: m68k_op_cmp_32_aw
        new(Operation.Cmp, 32, Form.Al), // 1355: m68k_op_cmp_32_al
        new(Operation.Cmp, 32, Form.Pcdi), // 1356: m68k_op_cmp_32_pcdi
        new(Operation.Cmp, 32, Form.Pcix), // 1357: m68k_op_cmp_32_pcix
        new(Operation.Cmp, 32, Form.I), // 1358: m68k_op_cmp_32_i
        new(Operation.Cmpa, 16, Form.D), // 1359: m68k_op_cmpa_16_d
        new(Operation.Cmpa, 16, Form.A), // 1360: m68k_op_cmpa_16_a
        new(Operation.Cmpa, 16, Form.Ai), // 1361: m68k_op_cmpa_16_ai
        new(Operation.Cmpa, 16, Form.Pi), // 1362: m68k_op_cmpa_16_pi
        new(Operation.Cmpa, 16, Form.Pd), // 1363: m68k_op_cmpa_16_pd
        new(Operation.Cmpa, 16, Form.Di), // 1364: m68k_op_cmpa_16_di
        new(Operation.Cmpa, 16, Form.Ix), // 1365: m68k_op_cmpa_16_ix
        new(Operation.Cmpa, 16, Form.Aw), // 1366: m68k_op_cmpa_16_aw
        new(Operation.Cmpa, 16, Form.Al), // 1367: m68k_op_cmpa_16_al
        new(Operation.Cmpa, 16, Form.Pcdi), // 1368: m68k_op_cmpa_16_pcdi
        new(Operation.Cmpa, 16, Form.Pcix), // 1369: m68k_op_cmpa_16_pcix
        new(Operation.Cmpa, 16, Form.I), // 1370: m68k_op_cmpa_16_i
        new(Operation.Eor, 8, Form.D), // 1371: m68k_op_eor_8_d
        new(Operation.Cmpm, 8), // 1372: m68k_op_cmpm_8
        new(Operation.Cmpm, 8, Form.Ay7), // 1373: m68k_op_cmpm_8_ay7
        new(Operation.Eor, 8, Form.Ai), // 1374: m68k_op_eor_8_ai
        new(Operation.Eor, 8, Form.Pi), // 1375: m68k_op_eor_8_pi
        new(Operation.Eor, 8, Form.Pi7), // 1376: m68k_op_eor_8_pi7
        new(Operation.Eor, 8, Form.Pd), // 1377: m68k_op_eor_8_pd
        new(Operation.Eor, 8, Form.Pd7), // 1378: m68k_op_eor_8_pd7
        new(Operation.Eor, 8, Form.Di), // 1379: m68k_op_eor_8_di
        new(Operation.Eor, 8, Form.Ix), // 1380: m68k_op_eor_8_ix
        new(Operation.Eor, 8, Form.Aw), // 1381: m68k_op_eor_8_aw
        new(Operation.Eor, 8, Form.Al), // 1382: m68k_op_eor_8_al
        new(Operation.Eor, 16, Form.D), // 1383: m68k_op_eor_16_d
        new(Operation.Cmpm, 16), // 1384: m68k_op_cmpm_16
        new(Operation.Eor, 16, Form.Ai), // 1385: m68k_op_eor_16_ai
        new(Operation.Eor, 16, Form.Pi), // 1386: m68k_op_eor_16_pi
        new(Operation.Eor, 16, Form.Pd), // 1387: m68k_op_eor_16_pd
        new(Operation.Eor, 16, Form.Di), // 1388: m68k_op_eor_16_di
        new(Operation.Eor, 16, Form.Ix), // 1389: m68k_op_eor_16_ix
        new(Operation.Eor, 16, Form.Aw), // 1390: m68k_op_eor_16_aw
        new(Operation.Eor, 16, Form.Al), // 1391: m68k_op_eor_16_al
        new(Operation.Eor, 32, Form.D), // 1392: m68k_op_eor_32_d
        new(Operation.Cmpm, 32), // 1393: m68k_op_cmpm_32
        new(Operation.Eor, 32, Form.Ai), // 1394: m68k_op_eor_32_ai
        new(Operation.Eor, 32, Form.Pi), // 1395: m68k_op_eor_32_pi
        new(Operation.Eor, 32, Form.Pd), // 1396: m68k_op_eor_32_pd
        new(Operation.Eor, 32, Form.Di), // 1397: m68k_op_eor_32_di
        new(Operation.Eor, 32, Form.Ix), // 1398: m68k_op_eor_32_ix
        new(Operation.Eor, 32, Form.Aw), // 1399: m68k_op_eor_32_aw
        new(Operation.Eor, 32, Form.Al), // 1400: m68k_op_eor_32_al
        new(Operation.Cmpa, 32, Form.D), // 1401: m68k_op_cmpa_32_d
        new(Operation.Cmpa, 32, Form.A), // 1402: m68k_op_cmpa_32_a
        new(Operation.Cmpa, 32, Form.Ai), // 1403: m68k_op_cmpa_32_ai
        new(Operation.Cmpa, 32, Form.Pi), // 1404: m68k_op_cmpa_32_pi
        new(Operation.Cmpa, 32, Form.Pd), // 1405: m68k_op_cmpa_32_pd
        new(Operation.Cmpa, 32, Form.Di), // 1406: m68k_op_cmpa_32_di
        new(Operation.Cmpa, 32, Form.Ix), // 1407: m68k_op_cmpa_32_ix
        new(Operation.Cmpa, 32, Form.Aw), // 1408: m68k_op_cmpa_32_aw
        new(Operation.Cmpa, 32, Form.Al), // 1409: m68k_op_cmpa_32_al
        new(Operation.Cmpa, 32, Form.Pcdi), // 1410: m68k_op_cmpa_32_pcdi
        new(Operation.Cmpa, 32, Form.Pcix), // 1411: m68k_op_cmpa_32_pcix
        new(Operation.Cmpa, 32, Form.I), // 1412: m68k_op_cmpa_32_i
        new(Operation.Cmpm, 8, Form.Ax7), // 1413: m68k_op_cmpm_8_ax7
        new(Operation.Cmpm, 8, Form.Axy7), // 1414: m68k_op_cmpm_8_axy7
        new(Operation.And, 8, Form.Er, Form.D), // 1415: m68k_op_and_8_er_d
        new(Operation.And, 8, Form.Er, Form.Ai), // 1416: m68k_op_and_8_er_ai
        new(Operation.And, 8, Form.Er, Form.Pi), // 1417: m68k_op_and_8_er_pi
        new(Operation.And, 8, Form.Er, Form.Pi7), // 1418: m68k_op_and_8_er_pi7
        new(Operation.And, 8, Form.Er, Form.Pd), // 1419: m68k_op_and_8_er_pd
        new(Operation.And, 8, Form.Er, Form.Pd7), // 1420: m68k_op_and_8_er_pd7
        new(Operation.And, 8, Form.Er, Form.Di), // 1421: m68k_op_and_8_er_di
        new(Operation.And, 8, Form.Er, Form.Ix), // 1422: m68k_op_and_8_er_ix
        new(Operation.And, 8, Form.Er, Form.Aw), // 1423: m68k_op_and_8_er_aw
        new(Operation.And, 8, Form.Er, Form.Al), // 1424: m68k_op_and_8_er_al
        new(Operation.And, 8, Form.Er, Form.Pcdi), // 1425: m68k_op_and_8_er_pcdi
        new(Operation.And, 8, Form.Er, Form.Pcix), // 1426: m68k_op_and_8_er_pcix
        new(Operation.And, 8, Form.Er, Form.I), // 1427: m68k_op_and_8_er_i
        new(Operation.And, 16, Form.Er, Form.D), // 1428: m68k_op_and_16_er_d
        new(Operation.And, 16, Form.Er, Form.Ai), // 1429: m68k_op_and_16_er_ai
        new(Operation.And, 16, Form.Er, Form.Pi), // 1430: m68k_op_and_16_er_pi
        new(Operation.And, 16, Form.Er, Form.Pd), // 1431: m68k_op_and_16_er_pd
        new(Operation.And, 16, Form.Er, Form.Di), // 1432: m68k_op_and_16_er_di
        new(Operation.And, 16, Form.Er, Form.Ix), // 1433: m68k_op_and_16_er_ix
        new(Operation.And, 16, Form.Er, Form.Aw), // 1434: m68k_op_and_16_er_aw
        new(Operation.And, 16, Form.Er, Form.Al), // 1435: m68k_op_and_16_er_al
        new(Operation.And, 16, Form.Er, Form.Pcdi), // 1436: m68k_op_and_16_er_pcdi
        new(Operation.And, 16, Form.Er, Form.Pcix), // 1437: m68k_op_and_16_er_pcix
        new(Operation.And, 16, Form.Er, Form.I), // 1438: m68k_op_and_16_er_i
        new(Operation.And, 32, Form.Er, Form.D), // 1439: m68k_op_and_32_er_d
        new(Operation.And, 32, Form.Er, Form.Ai), // 1440: m68k_op_and_32_er_ai
        new(Operation.And, 32, Form.Er, Form.Pi), // 1441: m68k_op_and_32_er_pi
        new(Operation.And, 32, Form.Er, Form.Pd), // 1442: m68k_op_and_32_er_pd
        new(Operation.And, 32, Form.Er, Form.Di), // 1443: m68k_op_and_32_er_di
        new(Operation.And, 32, Form.Er, Form.Ix), // 1444: m68k_op_and_32_er_ix
        new(Operation.And, 32, Form.Er, Form.Aw), // 1445: m68k_op_and_32_er_aw
        new(Operation.And, 32, Form.Er, Form.Al), // 1446: m68k_op_and_32_er_al
        new(Operation.And, 32, Form.Er, Form.Pcdi), // 1447: m68k_op_and_32_er_pcdi
        new(Operation.And, 32, Form.Er, Form.Pcix), // 1448: m68k_op_and_32_er_pcix
        new(Operation.And, 32, Form.Er, Form.I), // 1449: m68k_op_and_32_er_i
        new(Operation.Mulu, 16, Form.D), // 1450: m68k_op_mulu_16_d
        new(Operation.Mulu, 16, Form.Ai), // 1451: m68k_op_mulu_16_ai
        new(Operation.Mulu, 16, Form.Pi), // 1452: m68k_op_mulu_16_pi
        new(Operation.Mulu, 16, Form.Pd), // 1453: m68k_op_mulu_16_pd
        new(Operation.Mulu, 16, Form.Di), // 1454: m68k_op_mulu_16_di
        new(Operation.Mulu, 16, Form.Ix), // 1455: m68k_op_mulu_16_ix
        new(Operation.Mulu, 16, Form.Aw), // 1456: m68k_op_mulu_16_aw
        new(Operation.Mulu, 16, Form.Al), // 1457: m68k_op_mulu_16_al
        new(Operation.Mulu, 16, Form.Pcdi), // 1458: m68k_op_mulu_16_pcdi
        new(Operation.Mulu, 16, Form.Pcix), // 1459: m68k_op_mulu_16_pcix
        new(Operation.Mulu, 16, Form.I), // 1460: m68k_op_mulu_16_i
        new(Operation.Abcd, 8, Form.Rr), // 1461: m68k_op_abcd_8_rr
        new(Operation.Abcd, 8, Form.Mm), // 1462: m68k_op_abcd_8_mm
        new(Operation.Abcd, 8, Form.Mm, Form.Ay7), // 1463: m68k_op_abcd_8_mm_ay7
        new(Operation.And, 8, Form.Re, Form.Ai), // 1464: m68k_op_and_8_re_ai
        new(Operation.And, 8, Form.Re, Form.Pi), // 1465: m68k_op_and_8_re_pi
        new(Operation.And, 8, Form.Re, Form.Pi7), // 1466: m68k_op_and_8_re_pi7
        new(Operation.And, 8, Form.Re, Form.Pd), // 1467: m68k_op_and_8_re_pd
        new(Operation.And, 8, Form.Re, Form.Pd7), // 1468: m68k_op_and_8_re_pd7
        new(Operation.And, 8, Form.Re, Form.Di), // 1469: m68k_op_and_8_re_di
        new(Operation.And, 8, Form.Re, Form.Ix), // 1470: m68k_op_and_8_re_ix
        new(Operation.And, 8, Form.Re, Form.Aw), // 1471: m68k_op_and_8_re_aw
        new(Operation.And, 8, Form.Re, Form.Al), // 1472: m68k_op_and_8_re_al
        new(Operation.Exg, 32, Form.Dd), // 1473: m68k_op_exg_32_dd
        new(Operation.Exg, 32, Form.Aa), // 1474: m68k_op_exg_32_aa
        new(Operation.And, 16, Form.Re, Form.Ai), // 1475: m68k_op_and_16_re_ai
        new(Operation.And, 16, Form.Re, Form.Pi), // 1476: m68k_op_and_16_re_pi
        new(Operation.And, 16, Form.Re, Form.Pd), // 1477: m68k_op_and_16_re_pd
        new(Operation.And, 16, Form.Re, Form.Di), // 1478: m68k_op_and_16_re_di
        new(Operation.And, 16, Form.Re, Form.Ix), // 1479: m68k_op_and_16_re_ix
        new(Operation.And, 16, Form.Re, Form.Aw), // 1480: m68k_op_and_16_re_aw
        new(Operation.And, 16, Form.Re, Form.Al), // 1481: m68k_op_and_16_re_al
        new(Operation.Exg, 32, Form.Da), // 1482: m68k_op_exg_32_da
        new(Operation.And, 32, Form.Re, Form.Ai), // 1483: m68k_op_and_32_re_ai
        new(Operation.And, 32, Form.Re, Form.Pi), // 1484: m68k_op_and_32_re_pi
        new(Operation.And, 32, Form.Re, Form.Pd), // 1485: m68k_op_and_32_re_pd
        new(Operation.And, 32, Form.Re, Form.Di), // 1486: m68k_op_and_32_re_di
        new(Operation.And, 32, Form.Re, Form.Ix), // 1487: m68k_op_and_32_re_ix
        new(Operation.And, 32, Form.Re, Form.Aw), // 1488: m68k_op_and_32_re_aw
        new(Operation.And, 32, Form.Re, Form.Al), // 1489: m68k_op_and_32_re_al
        new(Operation.Muls, 16, Form.D), // 1490: m68k_op_muls_16_d
        new(Operation.Muls, 16, Form.Ai), // 1491: m68k_op_muls_16_ai
        new(Operation.Muls, 16, Form.Pi), // 1492: m68k_op_muls_16_pi
        new(Operation.Muls, 16, Form.Pd), // 1493: m68k_op_muls_16_pd
        new(Operation.Muls, 16, Form.Di), // 1494: m68k_op_muls_16_di
        new(Operation.Muls, 16, Form.Ix), // 1495: m68k_op_muls_16_ix
        new(Operation.Muls, 16, Form.Aw), // 1496: m68k_op_muls_16_aw
        new(Operation.Muls, 16, Form.Al), // 1497: m68k_op_muls_16_al
        new(Operation.Muls, 16, Form.Pcdi), // 1498: m68k_op_muls_16_pcdi
        new(Operation.Muls, 16, Form.Pcix), // 1499: m68k_op_muls_16_pcix
        new(Operation.Muls, 16, Form.I), // 1500: m68k_op_muls_16_i
        new(Operation.Abcd, 8, Form.Mm, Form.Ax7), // 1501: m68k_op_abcd_8_mm_ax7
        new(Operation.Abcd, 8, Form.Mm, Form.Axy7), // 1502: m68k_op_abcd_8_mm_axy7
        new(Operation.Add, 8, Form.Er, Form.D), // 1503: m68k_op_add_8_er_d
        new(Operation.Add, 8, Form.Er, Form.Ai), // 1504: m68k_op_add_8_er_ai
        new(Operation.Add, 8, Form.Er, Form.Pi), // 1505: m68k_op_add_8_er_pi
        new(Operation.Add, 8, Form.Er, Form.Pi7), // 1506: m68k_op_add_8_er_pi7
        new(Operation.Add, 8, Form.Er, Form.Pd), // 1507: m68k_op_add_8_er_pd
        new(Operation.Add, 8, Form.Er, Form.Pd7), // 1508: m68k_op_add_8_er_pd7
        new(Operation.Add, 8, Form.Er, Form.Di), // 1509: m68k_op_add_8_er_di
        new(Operation.Add, 8, Form.Er, Form.Ix), // 1510: m68k_op_add_8_er_ix
        new(Operation.Add, 8, Form.Er, Form.Aw), // 1511: m68k_op_add_8_er_aw
        new(Operation.Add, 8, Form.Er, Form.Al), // 1512: m68k_op_add_8_er_al
        new(Operation.Add, 8, Form.Er, Form.Pcdi), // 1513: m68k_op_add_8_er_pcdi
        new(Operation.Add, 8, Form.Er, Form.Pcix), // 1514: m68k_op_add_8_er_pcix
        new(Operation.Add, 8, Form.Er, Form.I), // 1515: m68k_op_add_8_er_i
        new(Operation.Add, 16, Form.Er, Form.D), // 1516: m68k_op_add_16_er_d
        new(Operation.Add, 16, Form.Er, Form.A), // 1517: m68k_op_add_16_er_a
        new(Operation.Add, 16, Form.Er, Form.Ai), // 1518: m68k_op_add_16_er_ai
        new(Operation.Add, 16, Form.Er, Form.Pi), // 1519: m68k_op_add_16_er_pi
        new(Operation.Add, 16, Form.Er, Form.Pd), // 1520: m68k_op_add_16_er_pd
        new(Operation.Add, 16, Form.Er, Form.Di), // 1521: m68k_op_add_16_er_di
        new(Operation.Add, 16, Form.Er, Form.Ix), // 1522: m68k_op_add_16_er_ix
        new(Operation.Add, 16, Form.Er, Form.Aw), // 1523: m68k_op_add_16_er_aw
        new(Operation.Add, 16, Form.Er, Form.Al), // 1524: m68k_op_add_16_er_al
        new(Operation.Add, 16, Form.Er, Form.Pcdi), // 1525: m68k_op_add_16_er_pcdi
        new(Operation.Add, 16, Form.Er, Form.Pcix), // 1526: m68k_op_add_16_er_pcix
        new(Operation.Add, 16, Form.Er, Form.I), // 1527: m68k_op_add_16_er_i
        new(Operation.Add, 32, Form.Er, Form.D), // 1528: m68k_op_add_32_er_d
        new(Operation.Add, 32, Form.Er, Form.A), // 1529: m68k_op_add_32_er_a
        new(Operation.Add, 32, Form.Er, Form.Ai), // 1530: m68k_op_add_32_er_ai
        new(Operation.Add, 32, Form.Er, Form.Pi), // 1531: m68k_op_add_32_er_pi
        new(Operation.Add, 32, Form.Er, Form.Pd), // 1532: m68k_op_add_32_er_pd
        new(Operation.Add, 32, Form.Er, Form.Di), // 1533: m68k_op_add_32_er_di
        new(Operation.Add, 32, Form.Er, Form.Ix), // 1534: m68k_op_add_32_er_ix
        new(Operation.Add, 32, Form.Er, Form.Aw), // 1535: m68k_op_add_32_er_aw
        new(Operation.Add, 32, Form.Er, Form.Al), // 1536: m68k_op_add_32_er_al
        new(Operation.Add, 32, Form.Er, Form.Pcdi), // 1537: m68k_op_add_32_er_pcdi
        new(Operation.Add, 32, Form.Er, Form.Pcix), // 1538: m68k_op_add_32_er_pcix
        new(Operation.Add, 32, Form.Er, Form.I), // 1539: m68k_op_add_32_er_i
        new(Operation.Adda, 16, Form.D), // 1540: m68k_op_adda_16_d
        new(Operation.Adda, 16, Form.A), // 1541: m68k_op_adda_16_a
        new(Operation.Adda, 16, Form.Ai), // 1542: m68k_op_adda_16_ai
        new(Operation.Adda, 16, Form.Pi), // 1543: m68k_op_adda_16_pi
        new(Operation.Adda, 16, Form.Pd), // 1544: m68k_op_adda_16_pd
        new(Operation.Adda, 16, Form.Di), // 1545: m68k_op_adda_16_di
        new(Operation.Adda, 16, Form.Ix), // 1546: m68k_op_adda_16_ix
        new(Operation.Adda, 16, Form.Aw), // 1547: m68k_op_adda_16_aw
        new(Operation.Adda, 16, Form.Al), // 1548: m68k_op_adda_16_al
        new(Operation.Adda, 16, Form.Pcdi), // 1549: m68k_op_adda_16_pcdi
        new(Operation.Adda, 16, Form.Pcix), // 1550: m68k_op_adda_16_pcix
        new(Operation.Adda, 16, Form.I), // 1551: m68k_op_adda_16_i
        new(Operation.Addx, 8, Form.Rr), // 1552: m68k_op_addx_8_rr
        new(Operation.Addx, 8, Form.Mm), // 1553: m68k_op_addx_8_mm
        new(Operation.Addx, 8, Form.Mm, Form.Ay7), // 1554: m68k_op_addx_8_mm_ay7
        new(Operation.Add, 8, Form.Re, Form.Ai), // 1555: m68k_op_add_8_re_ai
        new(Operation.Add, 8, Form.Re, Form.Pi), // 1556: m68k_op_add_8_re_pi
        new(Operation.Add, 8, Form.Re, Form.Pi7), // 1557: m68k_op_add_8_re_pi7
        new(Operation.Add, 8, Form.Re, Form.Pd), // 1558: m68k_op_add_8_re_pd
        new(Operation.Add, 8, Form.Re, Form.Pd7), // 1559: m68k_op_add_8_re_pd7
        new(Operation.Add, 8, Form.Re, Form.Di), // 1560: m68k_op_add_8_re_di
        new(Operation.Add, 8, Form.Re, Form.Ix), // 1561: m68k_op_add_8_re_ix
        new(Operation.Add, 8, Form.Re, Form.Aw), // 1562: m68k_op_add_8_re_aw
        new(Operation.Add, 8, Form.Re, Form.Al), // 1563: m68k_op_add_8_re_al
        new(Operation.Addx, 16, Form.Rr), // 1564: m68k_op_addx_16_rr
        new(Operation.Addx, 16, Form.Mm), // 1565: m68k_op_addx_16_mm
        new(Operation.Add, 16, Form.Re, Form.Ai), // 1566: m68k_op_add_16_re_ai
        new(Operation.Add, 16, Form.Re, Form.Pi), // 1567: m68k_op_add_16_re_pi
        new(Operation.Add, 16, Form.Re, Form.Pd), // 1568: m68k_op_add_16_re_pd
        new(Operation.Add, 16, Form.Re, Form.Di), // 1569: m68k_op_add_16_re_di
        new(Operation.Add, 16, Form.Re, Form.Ix), // 1570: m68k_op_add_16_re_ix
        new(Operation.Add, 16, Form.Re, Form.Aw), // 1571: m68k_op_add_16_re_aw
        new(Operation.Add, 16, Form.Re, Form.Al), // 1572: m68k_op_add_16_re_al
        new(Operation.Addx, 32, Form.Rr), // 1573: m68k_op_addx_32_rr
        new(Operation.Addx, 32, Form.Mm), // 1574: m68k_op_addx_32_mm
        new(Operation.Add, 32, Form.Re, Form.Ai), // 1575: m68k_op_add_32_re_ai
        new(Operation.Add, 32, Form.Re, Form.Pi), // 1576: m68k_op_add_32_re_pi
        new(Operation.Add, 32, Form.Re, Form.Pd), // 1577: m68k_op_add_32_re_pd
        new(Operation.Add, 32, Form.Re, Form.Di), // 1578: m68k_op_add_32_re_di
        new(Operation.Add, 32, Form.Re, Form.Ix), // 1579: m68k_op_add_32_re_ix
        new(Operation.Add, 32, Form.Re, Form.Aw), // 1580: m68k_op_add_32_re_aw
        new(Operation.Add, 32, Form.Re, Form.Al), // 1581: m68k_op_add_32_re_al
        new(Operation.Adda, 32, Form.D), // 1582: m68k_op_adda_32_d
        new(Operation.Adda, 32, Form.A), // 1583: m68k_op_adda_32_a
        new(Operation.Adda, 32, Form.Ai), // 1584: m68k_op_adda_32_ai
        new(Operation.Adda, 32, Form.Pi), // 1585: m68k_op_adda_32_pi
        new(Operation.Adda, 32, Form.Pd), // 1586: m68k_op_adda_32_pd
        new(Operation.Adda, 32, Form.Di), // 1587: m68k_op_adda_32_di
        new(Operation.Adda, 32, Form.Ix), // 1588: m68k_op_adda_32_ix
        new(Operation.Adda, 32, Form.Aw), // 1589: m68k_op_adda_32_aw
        new(Operation.Adda, 32, Form.Al), // 1590: m68k_op_adda_32_al
        new(Operation.Adda, 32, Form.Pcdi), // 1591: m68k_op_adda_32_pcdi
        new(Operation.Adda, 32, Form.Pcix), // 1592: m68k_op_adda_32_pcix
        new(Operation.Adda, 32, Form.I), // 1593: m68k_op_adda_32_i
        new(Operation.Addx, 8, Form.Mm, Form.Ax7), // 1594: m68k_op_addx_8_mm_ax7
        new(Operation.Addx, 8, Form.Mm, Form.Axy7), // 1595: m68k_op_addx_8_mm_axy7
        new(Operation.Asr, 8, Form.S), // 1596: m68k_op_asr_8_s
        new(Operation.Lsr, 8, Form.S), // 1597: m68k_op_lsr_8_s
        new(Operation.Roxr, 8, Form.S), // 1598: m68k_op_roxr_8_s
        new(Operation.Ror, 8, Form.S), // 1599: m68k_op_ror_8_s
        new(Operation.Asr, 8, Form.R), // 1600: m68k_op_asr_8_r
        new(Operation.Lsr, 8, Form.R), // 1601: m68k_op_lsr_8_r
        new(Operation.Roxr, 8, Form.R), // 1602: m68k_op_roxr_8_r
        new(Operation.Ror, 8, Form.R), // 1603: m68k_op_ror_8_r
        new(Operation.Asr, 16, Form.S), // 1604: m68k_op_asr_16_s
        new(Operation.Lsr, 16, Form.S), // 1605: m68k_op_lsr_16_s
        new(Operation.Roxr, 16, Form.S), // 1606: m68k_op_roxr_16_s
        new(Operation.Ror, 16, Form.S), // 1607: m68k_op_ror_16_s
        new(Operation.Asr, 16, Form.R), // 1608: m68k_op_asr_16_r
        new(Operation.Lsr, 16, Form.R), // 1609: m68k_op_lsr_16_r
        new(Operation.Roxr, 16, Form.R), // 1610: m68k_op_roxr_16_r
        new(Operation.Ror, 16, Form.R), // 1611: m68k_op_ror_16_r
        new(Operation.Asr, 32, Form.S), // 1612: m68k_op_asr_32_s
        new(Operation.Lsr, 32, Form.S), // 1613: m68k_op_lsr_32_s
        new(Operation.Roxr, 32, Form.S), // 1614: m68k_op_roxr_32_s
        new(Operation.Ror, 32, Form.S), // 1615: m68k_op_ror_32_s
        new(Operation.Asr, 32, Form.R), // 1616: m68k_op_asr_32_r
        new(Operation.Lsr, 32, Form.R), // 1617: m68k_op_lsr_32_r
        new(Operation.Roxr, 32, Form.R), // 1618: m68k_op_roxr_32_r
        new(Operation.Ror, 32, Form.R), // 1619: m68k_op_ror_32_r
        new(Operation.Asr, 16, Form.Ai), // 1620: m68k_op_asr_16_ai
        new(Operation.Asr, 16, Form.Pi), // 1621: m68k_op_asr_16_pi
        new(Operation.Asr, 16, Form.Pd), // 1622: m68k_op_asr_16_pd
        new(Operation.Asr, 16, Form.Di), // 1623: m68k_op_asr_16_di
        new(Operation.Asr, 16, Form.Ix), // 1624: m68k_op_asr_16_ix
        new(Operation.Asr, 16, Form.Aw), // 1625: m68k_op_asr_16_aw
        new(Operation.Asr, 16, Form.Al), // 1626: m68k_op_asr_16_al
        new(Operation.Asl, 8, Form.S), // 1627: m68k_op_asl_8_s
        new(Operation.Lsl, 8, Form.S), // 1628: m68k_op_lsl_8_s
        new(Operation.Roxl, 8, Form.S), // 1629: m68k_op_roxl_8_s
        new(Operation.Rol, 8, Form.S), // 1630: m68k_op_rol_8_s
        new(Operation.Asl, 8, Form.R), // 1631: m68k_op_asl_8_r
        new(Operation.Lsl, 8, Form.R), // 1632: m68k_op_lsl_8_r
        new(Operation.Roxl, 8, Form.R), // 1633: m68k_op_roxl_8_r
        new(Operation.Rol, 8, Form.R), // 1634: m68k_op_rol_8_r
        new(Operation.Asl, 16, Form.S), // 1635: m68k_op_asl_16_s
        new(Operation.Lsl, 16, Form.S), // 1636: m68k_op_lsl_16_s
        new(Operation.Roxl, 16, Form.S), // 1637: m68k_op_roxl_16_s
        new(Operation.Rol, 16, Form.S), // 1638: m68k_op_rol_16_s
        new(Operation.Asl, 16, Form.R), // 1639: m68k_op_asl_16_r
        new(Operation.Lsl, 16, Form.R), // 1640: m68k_op_lsl_16_r
        new(Operation.Roxl, 16, Form.R), // 1641: m68k_op_roxl_16_r
        new(Operation.Rol, 16, Form.R), // 1642: m68k_op_rol_16_r
        new(Operation.Asl, 32, Form.S), // 1643: m68k_op_asl_32_s
        new(Operation.Lsl, 32, Form.S), // 1644: m68k_op_lsl_32_s
        new(Operation.Roxl, 32, Form.S), // 1645: m68k_op_roxl_32_s
        new(Operation.Rol, 32, Form.S), // 1646: m68k_op_rol_32_s
        new(Operation.Asl, 32, Form.R), // 1647: m68k_op_asl_32_r
        new(Operation.Lsl, 32, Form.R), // 1648: m68k_op_lsl_32_r
        new(Operation.Roxl, 32, Form.R), // 1649: m68k_op_roxl_32_r
        new(Operation.Rol, 32, Form.R), // 1650: m68k_op_rol_32_r
        new(Operation.Asl, 16, Form.Ai), // 1651: m68k_op_asl_16_ai
        new(Operation.Asl, 16, Form.Pi), // 1652: m68k_op_asl_16_pi
        new(Operation.Asl, 16, Form.Pd), // 1653: m68k_op_asl_16_pd
        new(Operation.Asl, 16, Form.Di), // 1654: m68k_op_asl_16_di
        new(Operation.Asl, 16, Form.Ix), // 1655: m68k_op_asl_16_ix
        new(Operation.Asl, 16, Form.Aw), // 1656: m68k_op_asl_16_aw
        new(Operation.Asl, 16, Form.Al), // 1657: m68k_op_asl_16_al
        new(Operation.Lsr, 16, Form.Ai), // 1658: m68k_op_lsr_16_ai
        new(Operation.Lsr, 16, Form.Pi), // 1659: m68k_op_lsr_16_pi
        new(Operation.Lsr, 16, Form.Pd), // 1660: m68k_op_lsr_16_pd
        new(Operation.Lsr, 16, Form.Di), // 1661: m68k_op_lsr_16_di
        new(Operation.Lsr, 16, Form.Ix), // 1662: m68k_op_lsr_16_ix
        new(Operation.Lsr, 16, Form.Aw), // 1663: m68k_op_lsr_16_aw
        new(Operation.Lsr, 16, Form.Al), // 1664: m68k_op_lsr_16_al
        new(Operation.Lsl, 16, Form.Ai), // 1665: m68k_op_lsl_16_ai
        new(Operation.Lsl, 16, Form.Pi), // 1666: m68k_op_lsl_16_pi
        new(Operation.Lsl, 16, Form.Pd), // 1667: m68k_op_lsl_16_pd
        new(Operation.Lsl, 16, Form.Di), // 1668: m68k_op_lsl_16_di
        new(Operation.Lsl, 16, Form.Ix), // 1669: m68k_op_lsl_16_ix
        new(Operation.Lsl, 16, Form.Aw), // 1670: m68k_op_lsl_16_aw
        new(Operation.Lsl, 16, Form.Al), // 1671: m68k_op_lsl_16_al
        new(Operation.Roxr, 16, Form.Ai), // 1672: m68k_op_roxr_16_ai
        new(Operation.Roxr, 16, Form.Pi), // 1673: m68k_op_roxr_16_pi
        new(Operation.Roxr, 16, Form.Pd), // 1674: m68k_op_roxr_16_pd
        new(Operation.Roxr, 16, Form.Di), // 1675: m68k_op_roxr_16_di
        new(Operation.Roxr, 16, Form.Ix), // 1676: m68k_op_roxr_16_ix
        new(Operation.Roxr, 16, Form.Aw), // 1677: m68k_op_roxr_16_aw
        new(Operation.Roxr, 16, Form.Al), // 1678: m68k_op_roxr_16_al
        new(Operation.Roxl, 16, Form.Ai), // 1679: m68k_op_roxl_16_ai
        new(Operation.Roxl, 16, Form.Pi), // 1680: m68k_op_roxl_16_pi
        new(Operation.Roxl, 16, Form.Pd), // 1681: m68k_op_roxl_16_pd
        new(Operation.Roxl, 16, Form.Di), // 1682: m68k_op_roxl_16_di
        new(Operation.Roxl, 16, Form.Ix), // 1683: m68k_op_roxl_16_ix
        new(Operation.Roxl, 16, Form.Aw), // 1684: m68k_op_roxl_16_aw
        new(Operation.Roxl, 16, Form.Al), // 1685: m68k_op_roxl_16_al
        new(Operation.Ror, 16, Form.Ai), // 1686: m68k_op_ror_16_ai
        new(Operation.Ror, 16, Form.Pi), // 1687: m68k_op_ror_16_pi
        new(Operation.Ror, 16, Form.Pd), // 1688: m68k_op_ror_16_pd
        new(Operation.Ror, 16, Form.Di), // 1689: m68k_op_ror_16_di
        new(Operation.Ror, 16, Form.Ix), // 1690: m68k_op_ror_16_ix
        new(Operation.Ror, 16, Form.Aw), // 1691: m68k_op_ror_16_aw
        new(Operation.Ror, 16, Form.Al), // 1692: m68k_op_ror_16_al
        new(Operation.Rol, 16, Form.Ai), // 1693: m68k_op_rol_16_ai
        new(Operation.Rol, 16, Form.Pi), // 1694: m68k_op_rol_16_pi
        new(Operation.Rol, 16, Form.Pd), // 1695: m68k_op_rol_16_pd
        new(Operation.Rol, 16, Form.Di), // 1696: m68k_op_rol_16_di
        new(Operation.Rol, 16, Form.Ix), // 1697: m68k_op_rol_16_ix
        new(Operation.Rol, 16, Form.Aw), // 1698: m68k_op_rol_16_aw
        new(Operation.Rol, 16, Form.Al), // 1699: m68k_op_rol_16_al
        new(Operation.LineF, 0), // 1700: m68k_op_1111
    ];

    internal static int GroupCount => Handlers.Length;

    internal static byte[] UniformClocks(ReadOnlySpan<ushort> groups, ReadOnlySpan<byte> clocks)
    {
        var seen = new bool[Handlers.Length];
        var costs = new byte[Handlers.Length];
        for (int i = 0; i < groups.Length; i++)
        {
            int group = groups[i];
            // Zero selects ordinary accounting for exceptions and variable-cost groups.
            costs[group] = !seen[group] || costs[group] == clocks[i] ? clocks[i] : (byte)0;
            seen[group] = true;
        }
        return costs;
    }

    internal static Descriptor Get(uint group)
    {
        if (group >= (uint)Handlers.Length) throw new ArgumentOutOfRangeException(nameof(group));
        return Handlers[checked((int)group)];
    }
}
