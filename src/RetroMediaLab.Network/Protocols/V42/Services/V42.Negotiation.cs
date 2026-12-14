using System.Diagnostics;
using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V14;
using RetroMediaLab.Network.Protocols.HDLC;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V42Bis;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.Network.Protocols.V42;
public sealed partial class V42Protocol : IModemInStream, IModemOutStream
{
    private void HandleSabme(byte address, byte control)
    {
        if (_phase == Phase.Connected)
            Trace.TraceWarning(ModemProtocolDiagnostics.HandleSabmeMessage21);
        else
            Trace.TraceInformation(ModemProtocolDiagnostics.HandleSabmeMessage22);
        SendFrame([address, (byte)(0x63 | (control & 0x10))]);
        _phase = Phase.Connected;
        _txSeqNum = 0;
        _rxSeqNum = 0;
        _txSeqAck = 0;
        _receiverReady = true;
    }

    private void HandleDisc(byte address)
    {
        Trace.TraceInformation(ModemProtocolDiagnostics.HandleDiscMessage23);
        _phase = Phase.Release;
        SendFrame([address, 0x73]);
    }

    private void HandleXid(List<byte> rxFrame)
    {
        uint maxCodeWords = 512;
        int maxStringLength = 6;
        _compressionEnabled = false;
        if (rxFrame[2] != 0x82)
        {
            Trace.TraceWarning($"{ModemProtocolDiagnostics.HandleXidMessage24}{rxFrame[2]:x2}");
            return;
        }

        int userDataOffset = 0;
        for (int i = 3; i < rxFrame.Count - 2;)
        {
            ushort groupSize = (ushort)(rxFrame[i + 1] * 256 + rxFrame[i + 2]);
            const byte parameterGroup = 0x80;
            const byte privateGroup = 0xf0;
            const byte userDataGroup = 0xff;
            byte groupId = rxFrame[i];
            if (groupId == userDataGroup)
                userDataOffset = i;
            else if (groupId != parameterGroup && groupId != privateGroup)
            {
                Trace.TraceInformation($"{ModemProtocolDiagnostics.HandleXidMessage25}{rxFrame[i]:x2}");
                i += groupSize + 3;
                continue;
            }

            i += 3;
            int end = i + groupSize;
            while (i < end)
            {
                byte parameterId = rxFrame[i++];
                byte parameterSize = rxFrame[i++];
                switch (parameterId)
                {
                    case 0:
                        break;
                    case 1:
                        if (groupId == privateGroup)
                        {
                            Debug.WriteLine($"{ModemProtocolDiagnostics.HandleXidMessage26}{rxFrame[i]:x}");
                            if (rxFrame[i] == 3)
                                _compressionEnabled = true;
                            else
                                rxFrame[i] = 0;
                        }

                        break;
                    case 2:
                        if (groupId == privateGroup)
                        {
                            if (parameterSize <= 4)
                            {
                                uint value = 0;
                                for (byte j = 0; j < parameterSize; j++)
                                    value = (value << 8) | rxFrame[i + j];
                                Debug.WriteLine($"{ModemProtocolDiagnostics.HandleXidMessage27}{value}");
                                maxCodeWords = value;
                            }
                            else
                                Trace.TraceWarning($"{ModemProtocolDiagnostics.HandleXidMessage28}{parameterId}{ModemProtocolDiagnostics.HandleXidMessage29}{parameterSize:x}");
                        }

                        break;
                    case 3:
                        if (groupId == parameterGroup)
                        {
                            if (parameterSize <= 4)
                            {
                                uint value = 0;
                                for (byte j = 0; j < parameterSize; j++)
                                    value |= (uint)rxFrame[i + j] << (8 * j);
                                Debug.WriteLine($"{ModemProtocolDiagnostics.HandleXidMessage30}{value:x}");
                            }
                            else
                                Trace.TraceWarning($"{ModemProtocolDiagnostics.HandleXidMessage28}{parameterId}{ModemProtocolDiagnostics.HandleXidMessage29}{parameterSize:x}");
                        }
                        else if (groupId == privateGroup)
                        {
                            if (parameterSize <= 4)
                            {
                                uint value = 0;
                                for (byte j = 0; j < parameterSize; j++)
                                    value = (value << 8) | rxFrame[i + j];
                                Debug.WriteLine($"{ModemProtocolDiagnostics.HandleXidMessage31}{value}");
                                maxStringLength = unchecked((int)value);
                            }
                            else
                                Trace.TraceWarning($"{ModemProtocolDiagnostics.HandleXidMessage28}{parameterId}{ModemProtocolDiagnostics.HandleXidMessage29}{parameterSize:x}");
                        }

                        break;
                    case 5:
                        if (groupId == parameterGroup)
                        {
                            if (parameterSize <= 4)
                            {
                                uint value = 0;
                                for (byte j = 0; j < parameterSize; j++)
                                    value = (value << 8) | rxFrame[i + j];
                                _txMaxSize = value / 8;
                                Debug.WriteLine($"{ModemProtocolDiagnostics.HandleXidMessage32}{value}{ModemProtocolDiagnostics.HandleXidMessage33}");
                            }
                            else
                                Trace.TraceWarning($"{ModemProtocolDiagnostics.HandleXidMessage28}{parameterId}{ModemProtocolDiagnostics.HandleXidMessage29}{parameterSize:x}");
                        }

                        break;
                    case 6:
                        if (groupId == parameterGroup)
                        {
                            if (parameterSize <= 4)
                            {
                                uint value = 0;
                                for (byte j = 0; j < parameterSize; j++)
                                    value = (value << 8) | rxFrame[i + j];
                                Debug.WriteLine($"{ModemProtocolDiagnostics.HandleXidMessage34}{value}{ModemProtocolDiagnostics.HandleXidMessage33}");
                            }
                            else
                                Trace.TraceWarning($"{ModemProtocolDiagnostics.HandleXidMessage28}{parameterId}{ModemProtocolDiagnostics.HandleXidMessage29}{parameterSize:x}");
                        }

                        break;
                    case 7:
                        if (groupId == parameterGroup)
                        {
                            if (parameterSize <= 4)
                            {
                                uint value = 0;
                                for (byte j = 0; j < parameterSize; j++)
                                    value = (value << 8) | rxFrame[i + j];
                                _txWindow = unchecked((int)value);
                                Debug.WriteLine($"{ModemProtocolDiagnostics.HandleXidMessage35}{value}");
                            }
                            else
                                Trace.TraceWarning($"{ModemProtocolDiagnostics.HandleXidMessage28}{parameterId}{ModemProtocolDiagnostics.HandleXidMessage29}{parameterSize:x}");
                        }

                        break;
                    case 8:
                        if (groupId == parameterGroup)
                        {
                            if (parameterSize <= 4)
                            {
                                uint value = 0;
                                for (byte j = 0; j < parameterSize; j++)
                                    value = (value << 8) | rxFrame[i + j];
                                Debug.WriteLine($"{ModemProtocolDiagnostics.HandleXidMessage36}{value}");
                            }
                            else
                                Trace.TraceWarning($"{ModemProtocolDiagnostics.HandleXidMessage28}{parameterId}{ModemProtocolDiagnostics.HandleXidMessage29}{parameterSize:x}");
                        }

                        break;
                    default:
                        Trace.TraceWarning($"{ModemProtocolDiagnostics.HandleXidMessage37}{parameterId}{ModemProtocolDiagnostics.HandleXidMessage38}{parameterSize:x}{ModemProtocolDiagnostics.HandleXidMessage39}{groupId:x}{ModemProtocolDiagnostics.HandleXidMessage40}");
                        break;
                }

                i += parameterSize;
            }
        }

        if (userDataOffset != 0)
            rxFrame.RemoveRange(userDataOffset, rxFrame.Count - userDataOffset);
        SendFrame(rxFrame);
        if (_compressionEnabled)
        {
            Trace.TraceInformation($"{ModemProtocolDiagnostics.HandleXidMessage41}{maxCodeWords}");
            _compressor = new(maxCodeWords, maxStringLength);
            _decompressor = new(maxCodeWords, maxStringLength);
        }
    }
}
