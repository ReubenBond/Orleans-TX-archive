using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Operations.Implementation
{
    [Serializable]
    public class Settings
    {
        /// <summary>
        /// If true, all composed operations run non-transactionally, and all storage is non-transactional
        /// </summary>
        public bool AllTransactionsDisabled;
    }
}
