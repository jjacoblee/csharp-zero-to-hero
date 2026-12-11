using System;
using M28.Devices.Support;

namespace M28.Devices.Exercises
{
    /// <summary>
    /// Turns the answer of a Modbus device into numbers. The transport (serial RTU or TCP) has
    /// already removed its own wrapping; what arrives here is the part both share, the PDU.
    /// </summary>
    public static class ModbusResponse
    {
        // EXERCISE 3a: Read the registers out of the answer to "read holding registers".
        //   A normal answer:      [0] 0x03   [1] number of data bytes   [2..] the registers, 2 bytes each, high byte first
        //   An exception answer:  [0] 0x83   [1] exception code         (function code with the top bit set)
        //   - null, or fewer than 2 bytes           -> ModbusFrameException
        //   - pdu[0] is 0x83                        -> ModbusException(pdu[1])
        //   - pdu[0] is anything else but 0x03      -> ModbusFrameException
        //   - pdu[1] is not 2 x expectedCount, or the length is not 2 + pdu[1] -> ModbusFrameException
        //   Otherwise return the registers as ushort[].
        public static ushort[] ParseRegisters(byte[] pdu, int expectedCount)
        {
            throw new NotImplementedException("TODO");
        }

        // EXERCISE 3b: Two 16-bit registers hold one 32-bit floating point number. Put them
        // together: the HIGH word is the upper 16 bits. 'order' says whether the high word is
        // 'first' or 'second'. Then reinterpret the 32 bits as a float with
        // BitConverter.ToSingle(BitConverter.GetBytes(bits), 0).
        public static float ToSingle(ushort first, ushort second, WordOrder order)
        {
            throw new NotImplementedException("TODO");
        }
    }
}
