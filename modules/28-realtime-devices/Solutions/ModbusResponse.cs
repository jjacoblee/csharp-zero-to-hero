using System;
using M28.Devices.Support;

namespace M28.Devices.Solutions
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
            if (pdu == null || pdu.Length < 2) throw new ModbusFrameException("The answer is too short.");
            if (pdu[0] == 0x83) throw new ModbusException(pdu[1]);
            if (pdu[0] != 0x03) throw new ModbusFrameException("Expected function 3, got " + pdu[0] + ".");

            if (pdu[1] != expectedCount * 2 || pdu.Length != 2 + pdu[1])
            {
                throw new ModbusFrameException("Expected " + expectedCount + " registers, but the answer has another size.");
            }

            var registers = new ushort[expectedCount];
            for (var i = 0; i < expectedCount; i++)
            {
                registers[i] = (ushort)((pdu[2 + 2 * i] << 8) | pdu[3 + 2 * i]);
            }

            return registers;
        }

        // EXERCISE 3b: Two 16-bit registers hold one 32-bit floating point number. Put them
        // together: the HIGH word is the upper 16 bits. 'order' says whether the high word is
        // 'first' or 'second'. Then reinterpret the 32 bits as a float with
        // BitConverter.ToSingle(BitConverter.GetBytes(bits), 0).
        public static float ToSingle(ushort first, ushort second, WordOrder order)
        {
            var high = order == WordOrder.HighWordFirst ? first : second;
            var low = order == WordOrder.HighWordFirst ? second : first;

            var bits = ((uint)high << 16) | low;
            return BitConverter.ToSingle(BitConverter.GetBytes(bits), 0);
        }
    }
}
