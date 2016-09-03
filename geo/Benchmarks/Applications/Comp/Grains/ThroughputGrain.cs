//using System;
//using System.Collections.Generic;
//using System.Linq;
//using System.Text;
//using System.Threading;
//using System.Threading.Tasks;

//namespace Comp.Grains
//{
//    class ThroughputClient<IClient> : GrainWithGuidKey

//    {
//        IClient Client;
//        protected CancellationTokenSource ctokensource = new CancellationTokenSource();
//        protected TaskCompletionSource<Exception> completed = new TaskCompletionSource<Exception>();

//        public async Task generate()
//        {
//            while (!ctokensource.Token.IsCancellationRequested)
//            {

//                count++;
//                promise = new TaskCompletionSource<TimeSpan>();

//                var cts = new CancellationTokenSource();
//                cts.CancelAfter(2000);

//                stopwatch.Restart();

//                await item.Update(clientnumber, count).ConfigureAwait(false); ;

//                var time1 = stopwatch.Elapsed;
//                TimeSpan time2;
//                try
//                {
//                    time2 = await promise.Task.WithCancellation(cts.Token).ConfigureAwait(false);
//                }
//                catch (System.OperationCanceledException e)
//                {
//                    time2 = TimeSpan.FromSeconds(0);
//                }


//                stopwatch.Stop();

//                return new KeyValuePair<TimeSpan, TimeSpan>(time1, time2);
//                var result = await Execute(); ;
//                HandleResult(result);
//            }

//        }
//    }
//}
