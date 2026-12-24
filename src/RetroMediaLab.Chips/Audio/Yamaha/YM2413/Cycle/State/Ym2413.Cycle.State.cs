
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Cycle
    {

        private readonly int[] _channelVolumes = [DefaultChannelVolume, DefaultChannelVolume, DefaultChannelVolume, DefaultChannelVolume, DefaultChannelVolume, DefaultChannelVolume, DefaultChannelVolume, DefaultChannelVolume, DefaultChannelVolume];
        private readonly State _state = new();

        private sealed class State
        {
            public uint chip_type;
            public uint cycles;
            public Patch[] patchrom = [];
            public byte write_data;
            public byte write_a;
            public byte write_d;
            public byte write_a_en;
            public byte write_d_en;
            public byte write_fm_address;
            public byte write_fm_data;
            public byte write_mode_address;
            public byte address;
            public byte data;
            public byte eg_counter_state;
            public byte eg_counter_state_prev;
            public uint eg_timer;
            public byte eg_timer_low_lock;
            public byte eg_timer_carry;
            public byte eg_timer_shift;
            public byte eg_timer_shift_lock;
            public byte eg_timer_shift_stop;
            public readonly byte[] eg_state = new byte[OperatorPhaseCount];
            public readonly byte[] eg_level = new byte[OperatorPhaseCount];
            public byte eg_kon;
            public uint eg_dokon;
            public byte eg_off;
            public byte eg_rate;
            public byte eg_maxrate;
            public byte eg_zerorate;
            public byte eg_inc_lo;
            public byte eg_inc_hi;
            public byte eg_rate_hi;
            public ushort eg_sl;
            public ushort eg_ksltl;
            public byte eg_out;
            public byte eg_silent;
            public ushort pg_out;
            public uint pg_inc;
            public readonly uint[] pg_phase = new uint[OperatorPhaseCount];
            public uint pg_phase_next;
            public readonly short[] op_fb1 = new short[FmChannelCount];
            public readonly short[] op_fb2 = new short[FmChannelCount];
            public short op_fbsum;
            public short op_mod;
            public byte op_neg;
            public ushort op_logsin;
            public ushort op_exp_m;
            public ushort op_exp_s;
            public short ch_out;
            public short ch_out_hh;
            public short ch_out_tm;
            public short ch_out_bd;
            public short ch_out_sd;
            public short ch_out_tc;
            public ushort lfo_counter;
            public byte lfo_vib_counter;
            public ushort lfo_am_counter;
            public byte lfo_am_step;
            public byte lfo_am_dir;
            public byte lfo_am_car;
            public byte lfo_am_out;
            public readonly ushort[] fnum = new ushort[FmChannelCount];
            public readonly byte[] block = new byte[FmChannelCount];
            public readonly byte[] kon = new byte[FmChannelCount];
            public readonly byte[] son = new byte[FmChannelCount];
            public readonly byte[] vol = new byte[FmChannelCount];
            public readonly byte[] inst = new byte[FmChannelCount];
            public byte rhythm;
            public byte testmode;
            public readonly Patch patch = new();
            public byte c_tl;
            public byte c_dc;
            public byte c_dm;
            public byte c_fb;
            public byte c_am;
            public byte c_vib;
            public byte c_et;
            public byte c_ksr;
            public byte c_ksr_freq;
            public byte c_ksl_freq;
            public byte c_ksl_block;
            public byte c_multi;
            public byte c_ksl;
            public readonly byte[] c_adrr = new byte[EnvelopeRateCount];
            public byte c_sl;
            public ushort c_fnum;
            public ushort c_block;
            public sbyte rm_enable;
            public uint rm_noise;
            public uint rm_select;
            public byte rm_hh_bit2;
            public byte rm_hh_bit3;
            public byte rm_hh_bit7;
            public byte rm_hh_bit8;
            public byte rm_tc_bit3;
            public byte rm_tc_bit5;
            public short output_m;
            public short output_r;
        }
    }
}
