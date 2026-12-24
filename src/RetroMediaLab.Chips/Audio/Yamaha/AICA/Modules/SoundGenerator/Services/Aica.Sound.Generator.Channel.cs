namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.SoundGenerator;

internal sealed unsafe partial class AicaSoundGenerator
{
    private sealed partial class Channel
    {
        internal Channel(AicaSoundGenerator owner, int channelNumber)
        {
            _owner = owner;
            ChannelNumber = channelNumber;
        }
        internal bool Enabled
        {
            get => _enabled;
            set
            {
                _enabled = value;
                ulong bit = 1UL << ChannelNumber;
                if (value) _owner._activeChannels |= bit;
                else
                {
                    _owner._activeChannels &= ~bit;
                }
            }
        }

        internal void Init(byte* registers)
        {
            Ccd = (ChannelRegisters*)(registers + ChannelNumber * ChannelRegisterBytes);
            Feg.CoefficientsValid = false;
            Quiet = true;
            try
            {
                for (uint offset = 0; offset < ChannelRegisterBytes; offset += sizeof(ushort))
                    RegWrite(offset, sizeof(ushort));
            }
            finally { Quiet = false; }
            Disable();
        }

        internal static void InitAll(AicaSoundGenerator owner)
        {
            for (int index = 0; index < owner.Channels.Length; index++)
                owner.Channels[index].Init(owner._aica.Memory.Registers);
        }

    }
}
