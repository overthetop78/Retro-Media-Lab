using static RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed partial class Arm7Di
{
    private void DispatchBranchAndSystem(int opcode_hash, uint opcode, Span<Arm7RegisterPair> registers, ref int clockTicks)
    {
        unchecked
        {
            switch (opcode_hash)
            {
                    case 0xa00:
                    case 0xa01:
                    case 0xa02:
                    case 0xa03:
                    case 0xa04:
                    case 0xa05:
                    case 0xa06:
                    case 0xa07:
                    case 0xa08:
                    case 0xa09:
                    case 0xa0a:
                    case 0xa0b:
                    case 0xa0c:
                    case 0xa0d:
                    case 0xa0e:
                    case 0xa0f:

                    case 0xa10:
                    case 0xa11:
                    case 0xa12:
                    case 0xa13:
                    case 0xa14:
                    case 0xa15:
                    case 0xa16:
                    case 0xa17:
                    case 0xa18:
                    case 0xa19:
                    case 0xa1a:
                    case 0xa1b:
                    case 0xa1c:
                    case 0xa1d:
                    case 0xa1e:
                    case 0xa1f:

                    case 0xa20:
                    case 0xa21:
                    case 0xa22:
                    case 0xa23:
                    case 0xa24:
                    case 0xa25:
                    case 0xa26:
                    case 0xa27:
                    case 0xa28:
                    case 0xa29:
                    case 0xa2a:
                    case 0xa2b:
                    case 0xa2c:
                    case 0xa2d:
                    case 0xa2e:
                    case 0xa2f:

                    case 0xa30:
                    case 0xa31:
                    case 0xa32:
                    case 0xa33:
                    case 0xa34:
                    case 0xa35:
                    case 0xa36:
                    case 0xa37:
                    case 0xa38:
                    case 0xa39:
                    case 0xa3a:
                    case 0xa3b:
                    case 0xa3c:
                    case 0xa3d:
                    case 0xa3e:
                    case 0xa3f:

                    case 0xa40:
                    case 0xa41:
                    case 0xa42:
                    case 0xa43:
                    case 0xa44:
                    case 0xa45:
                    case 0xa46:
                    case 0xa47:
                    case 0xa48:
                    case 0xa49:
                    case 0xa4a:
                    case 0xa4b:
                    case 0xa4c:
                    case 0xa4d:
                    case 0xa4e:
                    case 0xa4f:

                    case 0xa50:
                    case 0xa51:
                    case 0xa52:
                    case 0xa53:
                    case 0xa54:
                    case 0xa55:
                    case 0xa56:
                    case 0xa57:
                    case 0xa58:
                    case 0xa59:
                    case 0xa5a:
                    case 0xa5b:
                    case 0xa5c:
                    case 0xa5d:
                    case 0xa5e:
                    case 0xa5f:

                    case 0xa60:
                    case 0xa61:
                    case 0xa62:
                    case 0xa63:
                    case 0xa64:
                    case 0xa65:
                    case 0xa66:
                    case 0xa67:
                    case 0xa68:
                    case 0xa69:
                    case 0xa6a:
                    case 0xa6b:
                    case 0xa6c:
                    case 0xa6d:
                    case 0xa6e:
                    case 0xa6f:

                    case 0xa70:
                    case 0xa71:
                    case 0xa72:
                    case 0xa73:
                    case 0xa74:
                    case 0xa75:
                    case 0xa76:
                    case 0xa77:
                    case 0xa78:
                    case 0xa79:
                    case 0xa7a:
                    case 0xa7b:
                    case 0xa7c:
                    case 0xa7d:
                    case 0xa7e:
                    case 0xa7f:

                    case 0xa80:
                    case 0xa81:
                    case 0xa82:
                    case 0xa83:
                    case 0xa84:
                    case 0xa85:
                    case 0xa86:
                    case 0xa87:
                    case 0xa88:
                    case 0xa89:
                    case 0xa8a:
                    case 0xa8b:
                    case 0xa8c:
                    case 0xa8d:
                    case 0xa8e:
                    case 0xa8f:

                    case 0xa90:
                    case 0xa91:
                    case 0xa92:
                    case 0xa93:
                    case 0xa94:
                    case 0xa95:
                    case 0xa96:
                    case 0xa97:
                    case 0xa98:
                    case 0xa99:
                    case 0xa9a:
                    case 0xa9b:
                    case 0xa9c:
                    case 0xa9d:
                    case 0xa9e:
                    case 0xa9f:

                    case 0xaa0:
                    case 0xaa1:
                    case 0xaa2:
                    case 0xaa3:
                    case 0xaa4:
                    case 0xaa5:
                    case 0xaa6:
                    case 0xaa7:
                    case 0xaa8:
                    case 0xaa9:
                    case 0xaaa:
                    case 0xaab:
                    case 0xaac:
                    case 0xaad:
                    case 0xaae:
                    case 0xaaf:

                    case 0xab0:
                    case 0xab1:
                    case 0xab2:
                    case 0xab3:
                    case 0xab4:
                    case 0xab5:
                    case 0xab6:
                    case 0xab7:
                    case 0xab8:
                    case 0xab9:
                    case 0xaba:
                    case 0xabb:
                    case 0xabc:
                    case 0xabd:
                    case 0xabe:
                    case 0xabf:

                    case 0xac0:
                    case 0xac1:
                    case 0xac2:
                    case 0xac3:
                    case 0xac4:
                    case 0xac5:
                    case 0xac6:
                    case 0xac7:
                    case 0xac8:
                    case 0xac9:
                    case 0xaca:
                    case 0xacb:
                    case 0xacc:
                    case 0xacd:
                    case 0xace:
                    case 0xacf:

                    case 0xad0:
                    case 0xad1:
                    case 0xad2:
                    case 0xad3:
                    case 0xad4:
                    case 0xad5:
                    case 0xad6:
                    case 0xad7:
                    case 0xad8:
                    case 0xad9:
                    case 0xada:
                    case 0xadb:
                    case 0xadc:
                    case 0xadd:
                    case 0xade:
                    case 0xadf:

                    case 0xae0:
                    case 0xae1:
                    case 0xae2:
                    case 0xae3:
                    case 0xae4:
                    case 0xae5:
                    case 0xae6:
                    case 0xae7:
                    case 0xae8:
                    case 0xae9:
                    case 0xaea:
                    case 0xaeb:
                    case 0xaec:
                    case 0xaed:
                    case 0xaee:
                    case 0xaef:

                    case 0xaf0:
                    case 0xaf1:
                    case 0xaf2:
                    case 0xaf3:
                    case 0xaf4:
                    case 0xaf5:
                    case 0xaf6:
                    case 0xaf7:
                    case 0xaf8:
                    case 0xaf9:
                    case 0xafa:
                    case 0xafb:
                    case 0xafc:
                    case 0xafd:
                    case 0xafe:
                    case 0xaff:
                    {

                        clockTicks += (int)CompilationConstants.ControlTransferCycles;
                        int offset = (int)(opcode & 0x00FFFFFF);
                        if ((offset & 0x00800000) != 0)
                        {
                            offset |= (int)0xFF000000u;
                        }
                        offset <<= 2;
                        registers[(int)RN_PC].I += (uint)(offset);
                        ArmNextPC = (uint)(registers[(int)RN_PC].I);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                    }
                    break;

                    case 0xb00:
                    case 0xb01:
                    case 0xb02:
                    case 0xb03:
                    case 0xb04:
                    case 0xb05:
                    case 0xb06:
                    case 0xb07:
                    case 0xb08:
                    case 0xb09:
                    case 0xb0a:
                    case 0xb0b:
                    case 0xb0c:
                    case 0xb0d:
                    case 0xb0e:
                    case 0xb0f:

                    case 0xb10:
                    case 0xb11:
                    case 0xb12:
                    case 0xb13:
                    case 0xb14:
                    case 0xb15:
                    case 0xb16:
                    case 0xb17:
                    case 0xb18:
                    case 0xb19:
                    case 0xb1a:
                    case 0xb1b:
                    case 0xb1c:
                    case 0xb1d:
                    case 0xb1e:
                    case 0xb1f:

                    case 0xb20:
                    case 0xb21:
                    case 0xb22:
                    case 0xb23:
                    case 0xb24:
                    case 0xb25:
                    case 0xb26:
                    case 0xb27:
                    case 0xb28:
                    case 0xb29:
                    case 0xb2a:
                    case 0xb2b:
                    case 0xb2c:
                    case 0xb2d:
                    case 0xb2e:
                    case 0xb2f:

                    case 0xb30:
                    case 0xb31:
                    case 0xb32:
                    case 0xb33:
                    case 0xb34:
                    case 0xb35:
                    case 0xb36:
                    case 0xb37:
                    case 0xb38:
                    case 0xb39:
                    case 0xb3a:
                    case 0xb3b:
                    case 0xb3c:
                    case 0xb3d:
                    case 0xb3e:
                    case 0xb3f:

                    case 0xb40:
                    case 0xb41:
                    case 0xb42:
                    case 0xb43:
                    case 0xb44:
                    case 0xb45:
                    case 0xb46:
                    case 0xb47:
                    case 0xb48:
                    case 0xb49:
                    case 0xb4a:
                    case 0xb4b:
                    case 0xb4c:
                    case 0xb4d:
                    case 0xb4e:
                    case 0xb4f:

                    case 0xb50:
                    case 0xb51:
                    case 0xb52:
                    case 0xb53:
                    case 0xb54:
                    case 0xb55:
                    case 0xb56:
                    case 0xb57:
                    case 0xb58:
                    case 0xb59:
                    case 0xb5a:
                    case 0xb5b:
                    case 0xb5c:
                    case 0xb5d:
                    case 0xb5e:
                    case 0xb5f:

                    case 0xb60:
                    case 0xb61:
                    case 0xb62:
                    case 0xb63:
                    case 0xb64:
                    case 0xb65:
                    case 0xb66:
                    case 0xb67:
                    case 0xb68:
                    case 0xb69:
                    case 0xb6a:
                    case 0xb6b:
                    case 0xb6c:
                    case 0xb6d:
                    case 0xb6e:
                    case 0xb6f:

                    case 0xb70:
                    case 0xb71:
                    case 0xb72:
                    case 0xb73:
                    case 0xb74:
                    case 0xb75:
                    case 0xb76:
                    case 0xb77:
                    case 0xb78:
                    case 0xb79:
                    case 0xb7a:
                    case 0xb7b:
                    case 0xb7c:
                    case 0xb7d:
                    case 0xb7e:
                    case 0xb7f:

                    case 0xb80:
                    case 0xb81:
                    case 0xb82:
                    case 0xb83:
                    case 0xb84:
                    case 0xb85:
                    case 0xb86:
                    case 0xb87:
                    case 0xb88:
                    case 0xb89:
                    case 0xb8a:
                    case 0xb8b:
                    case 0xb8c:
                    case 0xb8d:
                    case 0xb8e:
                    case 0xb8f:

                    case 0xb90:
                    case 0xb91:
                    case 0xb92:
                    case 0xb93:
                    case 0xb94:
                    case 0xb95:
                    case 0xb96:
                    case 0xb97:
                    case 0xb98:
                    case 0xb99:
                    case 0xb9a:
                    case 0xb9b:
                    case 0xb9c:
                    case 0xb9d:
                    case 0xb9e:
                    case 0xb9f:

                    case 0xba0:
                    case 0xba1:
                    case 0xba2:
                    case 0xba3:
                    case 0xba4:
                    case 0xba5:
                    case 0xba6:
                    case 0xba7:
                    case 0xba8:
                    case 0xba9:
                    case 0xbaa:
                    case 0xbab:
                    case 0xbac:
                    case 0xbad:
                    case 0xbae:
                    case 0xbaf:

                    case 0xbb0:
                    case 0xbb1:
                    case 0xbb2:
                    case 0xbb3:
                    case 0xbb4:
                    case 0xbb5:
                    case 0xbb6:
                    case 0xbb7:
                    case 0xbb8:
                    case 0xbb9:
                    case 0xbba:
                    case 0xbbb:
                    case 0xbbc:
                    case 0xbbd:
                    case 0xbbe:
                    case 0xbbf:

                    case 0xbc0:
                    case 0xbc1:
                    case 0xbc2:
                    case 0xbc3:
                    case 0xbc4:
                    case 0xbc5:
                    case 0xbc6:
                    case 0xbc7:
                    case 0xbc8:
                    case 0xbc9:
                    case 0xbca:
                    case 0xbcb:
                    case 0xbcc:
                    case 0xbcd:
                    case 0xbce:
                    case 0xbcf:

                    case 0xbd0:
                    case 0xbd1:
                    case 0xbd2:
                    case 0xbd3:
                    case 0xbd4:
                    case 0xbd5:
                    case 0xbd6:
                    case 0xbd7:
                    case 0xbd8:
                    case 0xbd9:
                    case 0xbda:
                    case 0xbdb:
                    case 0xbdc:
                    case 0xbdd:
                    case 0xbde:
                    case 0xbdf:

                    case 0xbe0:
                    case 0xbe1:
                    case 0xbe2:
                    case 0xbe3:
                    case 0xbe4:
                    case 0xbe5:
                    case 0xbe6:
                    case 0xbe7:
                    case 0xbe8:
                    case 0xbe9:
                    case 0xbea:
                    case 0xbeb:
                    case 0xbec:
                    case 0xbed:
                    case 0xbee:
                    case 0xbef:

                    case 0xbf0:
                    case 0xbf1:
                    case 0xbf2:
                    case 0xbf3:
                    case 0xbf4:
                    case 0xbf5:
                    case 0xbf6:
                    case 0xbf7:
                    case 0xbf8:
                    case 0xbf9:
                    case 0xbfa:
                    case 0xbfb:
                    case 0xbfc:
                    case 0xbfd:
                    case 0xbfe:
                    case 0xbff:
                    {

                        clockTicks += (int)CompilationConstants.ControlTransferCycles;
                        int offset = (int)(opcode & 0x00FFFFFF);
                        if ((offset & 0x00800000) != 0)
                        {
                            offset |= (int)0xFF000000u;
                        }
                        offset <<= 2;
                        registers[(int)RN_LR].I = (uint)(registers[(int)RN_PC].I - CompilationConstants.InstructionBytes);
                        registers[(int)RN_PC].I += (uint)(offset);
                        ArmNextPC = (uint)(registers[(int)RN_PC].I);
                        registers[(int)RN_PC].I += (uint)CompilationConstants.InstructionBytes;
                    }
                    break;

                    case 0xf00:
                    case 0xf01:
                    case 0xf02:
                    case 0xf03:
                    case 0xf04:
                    case 0xf05:
                    case 0xf06:
                    case 0xf07:
                    case 0xf08:
                    case 0xf09:
                    case 0xf0a:
                    case 0xf0b:
                    case 0xf0c:
                    case 0xf0d:
                    case 0xf0e:
                    case 0xf0f:

                    case 0xf10:
                    case 0xf11:
                    case 0xf12:
                    case 0xf13:
                    case 0xf14:
                    case 0xf15:
                    case 0xf16:
                    case 0xf17:
                    case 0xf18:
                    case 0xf19:
                    case 0xf1a:
                    case 0xf1b:
                    case 0xf1c:
                    case 0xf1d:
                    case 0xf1e:
                    case 0xf1f:

                    case 0xf20:
                    case 0xf21:
                    case 0xf22:
                    case 0xf23:
                    case 0xf24:
                    case 0xf25:
                    case 0xf26:
                    case 0xf27:
                    case 0xf28:
                    case 0xf29:
                    case 0xf2a:
                    case 0xf2b:
                    case 0xf2c:
                    case 0xf2d:
                    case 0xf2e:
                    case 0xf2f:

                    case 0xf30:
                    case 0xf31:
                    case 0xf32:
                    case 0xf33:
                    case 0xf34:
                    case 0xf35:
                    case 0xf36:
                    case 0xf37:
                    case 0xf38:
                    case 0xf39:
                    case 0xf3a:
                    case 0xf3b:
                    case 0xf3c:
                    case 0xf3d:
                    case 0xf3e:
                    case 0xf3f:

                    case 0xf40:
                    case 0xf41:
                    case 0xf42:
                    case 0xf43:
                    case 0xf44:
                    case 0xf45:
                    case 0xf46:
                    case 0xf47:
                    case 0xf48:
                    case 0xf49:
                    case 0xf4a:
                    case 0xf4b:
                    case 0xf4c:
                    case 0xf4d:
                    case 0xf4e:
                    case 0xf4f:

                    case 0xf50:
                    case 0xf51:
                    case 0xf52:
                    case 0xf53:
                    case 0xf54:
                    case 0xf55:
                    case 0xf56:
                    case 0xf57:
                    case 0xf58:
                    case 0xf59:
                    case 0xf5a:
                    case 0xf5b:
                    case 0xf5c:
                    case 0xf5d:
                    case 0xf5e:
                    case 0xf5f:

                    case 0xf60:
                    case 0xf61:
                    case 0xf62:
                    case 0xf63:
                    case 0xf64:
                    case 0xf65:
                    case 0xf66:
                    case 0xf67:
                    case 0xf68:
                    case 0xf69:
                    case 0xf6a:
                    case 0xf6b:
                    case 0xf6c:
                    case 0xf6d:
                    case 0xf6e:
                    case 0xf6f:

                    case 0xf70:
                    case 0xf71:
                    case 0xf72:
                    case 0xf73:
                    case 0xf74:
                    case 0xf75:
                    case 0xf76:
                    case 0xf77:
                    case 0xf78:
                    case 0xf79:
                    case 0xf7a:
                    case 0xf7b:
                    case 0xf7c:
                    case 0xf7d:
                    case 0xf7e:
                    case 0xf7f:

                    case 0xf80:
                    case 0xf81:
                    case 0xf82:
                    case 0xf83:
                    case 0xf84:
                    case 0xf85:
                    case 0xf86:
                    case 0xf87:
                    case 0xf88:
                    case 0xf89:
                    case 0xf8a:
                    case 0xf8b:
                    case 0xf8c:
                    case 0xf8d:
                    case 0xf8e:
                    case 0xf8f:

                    case 0xf90:
                    case 0xf91:
                    case 0xf92:
                    case 0xf93:
                    case 0xf94:
                    case 0xf95:
                    case 0xf96:
                    case 0xf97:
                    case 0xf98:
                    case 0xf99:
                    case 0xf9a:
                    case 0xf9b:
                    case 0xf9c:
                    case 0xf9d:
                    case 0xf9e:
                    case 0xf9f:

                    case 0xfa0:
                    case 0xfa1:
                    case 0xfa2:
                    case 0xfa3:
                    case 0xfa4:
                    case 0xfa5:
                    case 0xfa6:
                    case 0xfa7:
                    case 0xfa8:
                    case 0xfa9:
                    case 0xfaa:
                    case 0xfab:
                    case 0xfac:
                    case 0xfad:
                    case 0xfae:
                    case 0xfaf:

                    case 0xfb0:
                    case 0xfb1:
                    case 0xfb2:
                    case 0xfb3:
                    case 0xfb4:
                    case 0xfb5:
                    case 0xfb6:
                    case 0xfb7:
                    case 0xfb8:
                    case 0xfb9:
                    case 0xfba:
                    case 0xfbb:
                    case 0xfbc:
                    case 0xfbd:
                    case 0xfbe:
                    case 0xfbf:

                    case 0xfc0:
                    case 0xfc1:
                    case 0xfc2:
                    case 0xfc3:
                    case 0xfc4:
                    case 0xfc5:
                    case 0xfc6:
                    case 0xfc7:
                    case 0xfc8:
                    case 0xfc9:
                    case 0xfca:
                    case 0xfcb:
                    case 0xfcc:
                    case 0xfcd:
                    case 0xfce:
                    case 0xfcf:

                    case 0xfd0:
                    case 0xfd1:
                    case 0xfd2:
                    case 0xfd3:
                    case 0xfd4:
                    case 0xfd5:
                    case 0xfd6:
                    case 0xfd7:
                    case 0xfd8:
                    case 0xfd9:
                    case 0xfda:
                    case 0xfdb:
                    case 0xfdc:
                    case 0xfdd:
                    case 0xfde:
                    case 0xfdf:

                    case 0xfe0:
                    case 0xfe1:
                    case 0xfe2:
                    case 0xfe3:
                    case 0xfe4:
                    case 0xfe5:
                    case 0xfe6:
                    case 0xfe7:
                    case 0xfe8:
                    case 0xfe9:
                    case 0xfea:
                    case 0xfeb:
                    case 0xfec:
                    case 0xfed:
                    case 0xfee:
                    case 0xfef:

                    case 0xff0:
                    case 0xff1:
                    case 0xff2:
                    case 0xff3:
                    case 0xff4:
                    case 0xff5:
                    case 0xff6:
                    case 0xff7:
                    case 0xff8:
                    case 0xff9:
                    case 0xffa:
                    case 0xffb:
                    case 0xffc:
                    case 0xffd:
                    case 0xffe:
                    case 0xfff:

                    clockTicks += (int)CompilationConstants.ControlTransferCycles;
                    CPUSoftwareInterrupt();
                    break;
                    default:
                        CPUUndefinedException();
                        break;
            }
        }
    }
}
