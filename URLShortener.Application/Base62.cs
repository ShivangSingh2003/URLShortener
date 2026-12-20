using System;
using System.Collections.Generic;
using System.Text;

namespace URLShortener.Application
{
    public static class Base62
    {
        private const string chars = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
        public static string Encode(long uniqueId)
        {
            if(uniqueId < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(uniqueId), "Unique ID must be non-negative.");
            }
            var result = new StringBuilder();
            do
            {
                result.Insert(0, chars[(int)(uniqueId % 62)]);
                uniqueId /= 62;
            } while (uniqueId > 0);
            return result.ToString();
        }

        public static long Decode(string shortUrl)
        {
            if(string.IsNullOrEmpty(shortUrl))
            {
                return -1; // Invalid input
            }
            long result = 0;
            try
            {
                for (int i = 0; i < shortUrl.Length; i++)
                {
                    var index = chars.IndexOf(shortUrl[i]);
                    if (index == -1)
                    {
                        return -1; // Invalid character found
                    }
                    result = checked(result * 62 + index);
                }

            }
            catch (OverflowException)
            {
                return -1; // Overflow occurred
            }
            return result;
        }
    }
}
