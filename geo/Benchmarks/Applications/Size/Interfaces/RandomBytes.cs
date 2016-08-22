using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Size.Interfaces
{
    public static class RandomBytes
    {
        public static byte[] GetRandomByteArray(int numbytes)
        {
            return arrays.GetOrAdd(numbytes, (int s) =>
            {
                var bytes = new byte[numbytes];
                (new Random()).NextBytes(bytes);
                return bytes;
            });
        }

        private static ConcurrentDictionary<int, byte[]> arrays = new ConcurrentDictionary<int, byte[]>();

    }
}
