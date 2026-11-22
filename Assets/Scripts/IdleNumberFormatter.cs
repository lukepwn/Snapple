using System;

namespace Snapple.Juice
{
    /// <summary>
    /// Zero-GC number formatter designed for exponential idle clicker progression.
    /// Converts double-precision values up to 10^308 into compact engineering notation
    /// (e.g., "1.50K", "45.2M", "1.20B", "10.0T", "3.45Qa") into a pre-allocated character buffer.
    /// Eliminates all heap allocations and GC pressure during high-frequency taps.
    /// </summary>
    public static class IdleNumberFormatter
    {
        private static readonly string[] Suffixes = new string[]
        {
            "", "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc",
            "Ud", "Dd", "Td", "Qad", "Qid", "Sxd", "Spd", "Ocd", "Nod", "Vg"
        };

        private static readonly char[] SharedBuffer = new char[64];

        /// <summary>
        /// Formats a double value into the shared buffer without GC allocations.
        /// Returns the number of characters written.
        /// </summary>
        public static int FormatCompact(double value, char[] targetBuffer)
        {
            if (targetBuffer == null || targetBuffer.Length < 16)
            {
                return 0;
            }

            if (value <= 0.0)
            {
                targetBuffer[0] = '0';
                return 1;
            }

            if (double.IsInfinity(value) || double.IsNaN(value))
            {
                targetBuffer[0] = 'I';
                targetBuffer[1] = 'N';
                targetBuffer[2] = 'F';
                return 3;
            }

            if (value < 999999.5)
            {
                long integerVal = (long)Math.Round(value);
                return WriteLongGrouped(integerVal, targetBuffer, 0);
            }

            if (value < 1000000.0)
            {
                value = 1000000.0;
            }

            double log10 = Math.Log10(value);
            int expGroup = (int)Math.Floor(log10 / 3.0);

            if (expGroup < Suffixes.Length)
            {
                double divisor = Math.Pow(10.0, expGroup * 3);
                double scaled = value / divisor;

                int written = 0;
                if (scaled < 10.0)
                {
                    // e.g. 1.25M
                    written = WriteDecimal(scaled, 2, targetBuffer, 0);
                }
                else if (scaled < 100.0)
                {
                    // e.g. 12.5M
                    written = WriteDecimal(scaled, 1, targetBuffer, 0);
                }
                else
                {
                    // e.g. 125M
                    long whole = (long)Math.Round(scaled);
                    written = WriteLong(whole, targetBuffer, 0);
                }

                string suffix = Suffixes[expGroup];
                for (int i = 0; i < suffix.Length; i++)
                {
                    targetBuffer[written++] = suffix[i];
                }
                return written;
            }

            // Exceeds standard suffix table: output clean scientific notation (e.g. 1.45e45)
            double mantissa = value / Math.Pow(10.0, Math.Floor(log10));
            int exp = (int)Math.Floor(log10);
            int scWritten = WriteDecimal(mantissa, 2, targetBuffer, 0);
            targetBuffer[scWritten++] = 'e';
            scWritten = WriteLong(exp, targetBuffer, scWritten);
            return scWritten;
        }

        private static int WriteLongGrouped(long val, char[] buffer, int offset)
        {
            if (val < 1000)
            {
                return WriteLong(val, buffer, offset);
            }

            int digitCount = 0;
            long temp = val;
            while (temp > 0)
            {
                temp /= 10;
                digitCount++;
            }

            int commaCount = (digitCount - 1) / 3;
            int totalLen = digitCount + commaCount;
            int writeIdx = offset + totalLen - 1;

            temp = val;
            int groupDigits = 0;
            while (temp > 0)
            {
                if (groupDigits == 3)
                {
                    buffer[writeIdx--] = ',';
                    groupDigits = 0;
                }
                buffer[writeIdx--] = (char)('0' + (temp % 10));
                temp /= 10;
                groupDigits++;
            }

            return offset + totalLen;
        }

        private static int WriteLong(long val, char[] buffer, int offset)
        {
            if (val == 0)
            {
                buffer[offset] = '0';
                return offset + 1;
            }

            int count = 0;
            long temp = val;
            while (temp > 0)
            {
                temp /= 10;
                count++;
            }

            int writeIdx = offset + count - 1;
            temp = val;
            while (temp > 0)
            {
                buffer[writeIdx--] = (char)('0' + (temp % 10));
                temp /= 10;
            }
            return offset + count;
        }

        private static int WriteDecimal(double val, int decimalPlaces, char[] buffer, int offset)
        {
            long whole = (long)Math.Floor(val);
            int written = WriteLong(whole, buffer, offset);

            if (decimalPlaces <= 0) return written;

            buffer[written++] = '.';

            double fractional = val - whole;
            long fracInt = (long)Math.Round(fractional * Math.Pow(10, decimalPlaces));

            // Pad leading zeros if needed (e.g., 1.05)
            long check = (long)Math.Pow(10, decimalPlaces - 1);
            while (check > 1 && fracInt < check)
            {
                buffer[written++] = '0';
                check /= 10;
            }

            if (fracInt > 0)
            {
                written = WriteLong(fracInt, buffer, written);
            }
            else
            {
                for (int i = 0; i < decimalPlaces; i++)
                {
                    buffer[written++] = '0';
                }
            }

            return written;
        }

        /// <summary>
        /// Gets the shared buffer formatted for easy use.
        /// </summary>
        public static (char[] buffer, int length) FormatShared(double value)
        {
            int len = FormatCompact(value, SharedBuffer);
            return (SharedBuffer, len);
        }

        private static readonly char[] DualSharedBuffer = new char[128];

        /// <summary>
        /// Formats "current / max" directly into a pre-allocated buffer with 0 allocations.
        /// </summary>
        public static (char[] buffer, int length) FormatDual(double currentVal, double maxVal)
        {
            int w1 = FormatCompact(currentVal, DualSharedBuffer);
            DualSharedBuffer[w1++] = ' ';
            DualSharedBuffer[w1++] = '/';
            DualSharedBuffer[w1++] = ' ';

            // Format second number into a temporary slice
            int w2 = FormatCompact(maxVal, SharedBuffer);
            for (int i = 0; i < w2; i++)
            {
                DualSharedBuffer[w1++] = SharedBuffer[i];
            }

            return (DualSharedBuffer, w1);
        }
    }
}
