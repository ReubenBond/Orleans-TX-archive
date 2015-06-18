using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Benchmark
{
    class OperationDescriptor
    {
        public string Name { get; set; }

        public int FrequencyPercent { get; set; }

        public Func<Task> Operation { get; set; }
    }

    interface IWorkload
    {
        void Initialize();

        Task Warmup();

        List<OperationDescriptor> GetOperations();
    }
}
