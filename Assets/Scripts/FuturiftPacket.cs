using System;

public static class FuturiftPacket
{
    // Пакет UDP по учебному SDK Futurift.
    public static void Write(byte[] packet, float pitch, float roll)
    {
        Array.Clear(packet, 0, packet.Length);
        packet[0] = 255;
        packet[1] = 33;
        packet[2] = 12;
        packet[3] = 3;
        int offset = 4;
        ushort crc = 58005;
        for (int i = 1; i < offset; i++)
            crc = UpdateCrc(crc, packet[i]);

        WriteFloat(packet, ref offset, ref crc, pitch);
        WriteFloat(packet, ref offset, ref crc, roll);
        for (int i = 0; i < 4; i++)
        {
            packet[offset++] = 0;
            crc = UpdateCrc(crc, 0);
        }

        WriteEscaped(packet, ref offset, (byte)crc);
        WriteEscaped(packet, ref offset, (byte)(crc >> 8));
        packet[offset] = 254;
    }

    private static void WriteFloat(byte[] packet, ref int offset, ref ushort crc, float value)
    {
        int bits = BitConverter.SingleToInt32Bits(value);
        for (int i = 0; i < 4; i++)
        {
            byte part = (byte)(bits >> (i * 8));
            WriteEscaped(packet, ref offset, part);
            crc = UpdateCrc(crc, part);
        }
    }

    private static void WriteEscaped(byte[] packet, ref int offset, byte value)
    {
        // Байт 253 помечает служебные значения в данных.
        if (value >= 253)
        {
            packet[offset++] = 253;
            value -= 253;
        }

        packet[offset++] = value;
    }

    private static ushort UpdateCrc(ushort crc, byte value)
    {
        int folded = (crc >> 8 ^ value) & 255;
        folded ^= folded >> 4;
        return (ushort)((crc ^ folded << 4 ^ folded >> 3) << 8 ^ (folded ^ folded << 5) & 255);
    }
}
