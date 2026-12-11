using System;

namespace M28.Devices.Exercises
{
    /// <summary>
    /// Modbus RTU, the protocol on countless serial lines in plants. A request is a handful of
    /// bytes: who, what, where, how many, and a checksum.
    /// </summary>
    public static class ModbusRtu
    {
        // EXERCISE 2a: The Modbus checksum (CRC-16) over the first 'count' bytes of 'data'.
        //   crc starts as 0xFFFF.
        //   For each byte:  crc = crc XOR byte.  Then 8 times:
        //       if the lowest bit of crc is 1:  shift crc right by one, then XOR it with 0xA001
        //       otherwise:                      shift crc right by one
        //   The result is crc. Keep it a ushort all the way (cast after each calculation).
        public static ushort Crc16(byte[] data, int count)
        {
            throw new NotImplementedException("TODO");
        }

        // EXERCISE 2b: The 8 bytes that ask device 'unit' for 'count' holding registers from address 'start'.
        //   [0] unit      [1] 0x03 (function "read holding registers")
        //   [2] start, high byte    [3] start, low byte          (big-endian: high byte first)
        //   [4] count, high byte    [5] count, low byte
        //   [6] CRC, LOW byte       [7] CRC, high byte           (the CRC alone goes low byte first)
        // The CRC covers bytes 0 to 5. count must be 1 to 125, otherwise ArgumentOutOfRangeException.
        public static byte[] BuildReadHoldingRegisters(byte unit, ushort start, ushort count)
        {
            throw new NotImplementedException("TODO");
        }
    }
}
