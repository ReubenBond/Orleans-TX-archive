using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations
{
    public static class Support
    {
        public static int NURand(int C, int A, int X, int Y)
        {
            Random rnd = new Random();
            int fst = rnd.Next(0, A + 1);
            int snd = rnd.Next(X, Y + 1);
            return ((fst | snd + C) % (Y - X + 1) + X);
        }
    }
}
