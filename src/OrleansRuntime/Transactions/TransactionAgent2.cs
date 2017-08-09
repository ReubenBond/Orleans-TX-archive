

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Orleans.Runtime;
using Orleans.Concurrency;
using System.Threading;
using System.Linq;
using Orleans.Runtime.Configuration;

namespace Orleans.Transactions
{
    [Reentrant]
    internal class TransactionAgent2 : SystemTarget, ITransactionAgent, ITransactionAgentSystemTarget /*, ISiloShutdownParticipant*/
    {
        private readonly ITransactionServiceFactory serviceFactory;

        private readonly Logger logger;

        private HybridLogicalClock clock = new HybridLogicalClock();

        public TransactionAgent2(ILocalSiloDetails siloDetails, ITransactionServiceFactory serviceFactory)
            : base(Constants.TransactionAgentSystemTargetId, siloDetails.SiloAddress)
        {
            logger = LogManager.GetLogger("TransactionAgent");
            this.serviceFactory = serviceFactory;
        }

        public Task Start()
        {
            // this TA is stateless and requires no initialization work.
            return Task.CompletedTask;
        }

        public Task<ITransactionInfo> StartTransaction(bool readOnly, TimeSpan timeout)
        {
            var guid = Guid.NewGuid();
            var ts = clock.Read();

            if (logger.IsVerbose2) logger.Verbose2($"start transaction {guid} at {ts}");

            return Task.FromResult<ITransactionInfo>(new TransactionInfo2(guid, ts));
        }

        public async Task Commit(ITransactionInfo info)
        {
            var transactionInfo = (TransactionInfo2)info;

            transactionInfo.TimeStamp = clock.MergeAndRead(transactionInfo.TimeStamp);

            //TODO consider how ordering of participants and selection of tm affects perf
            var participants = transactionInfo.Participants.Keys.ToList();
            var tm = participants[0];
            var allReads = transactionInfo.Participants.Values.All(count => count.Writes == 0);

            var config = new ClusterConfiguration();

            if (logger.IsVerbose2) logger.Verbose2($"prepare {transactionInfo}"); 

            // ------ prepare phase

            var prepareTasks = new List<Task>();
            foreach (var p in participants)
            {
                prepareTasks.Add(p.Handle(new PrepareRequest()
                {
                    ShouldUseEarlyLockRelease = config.Globals.Transactions.UseEarlyLockRelease,
                    TimeStamp = transactionInfo.TimeStamp,
                    TransactionId = transactionInfo.TransactionId,
                    TransactionManager = tm,
                    AccessCount = transactionInfo.Participants[p]
                }));
            }

            transactionInfo.PrepareMessagesSent = true;

            try
            {
                await Task.WhenAll(prepareTasks);
            }
            catch (Exception e)
            {
                if (logger.IsVerbose) logger.Verbose($"{transactionInfo.TransactionId} prepare failed: {e}");

                if (e is OrleansPrepareFailedException)
                {
                    throw e;
                }
                else
                {
                    throw new OrleansPrepareFailedException(info.Id, "exception during prepare", e);
                }
            }

            // ------ commit phase

            if (allReads)
            {
                if (logger.IsVerbose2) logger.Verbose2($"{transactionInfo.TransactionId} commit skipped");

                return; // no prepare records were written, no commit record required
            }

            if (logger.IsVerbose2) logger.Verbose2($"{transactionInfo.TransactionId} committing");

            try
            {
                await tm.Handle(new CommitRequest()
                {
                    TransactionId = transactionInfo.TransactionId,
                    Participants = participants,
                    TimeStamp = transactionInfo.TimeStamp
                });
            }
            catch (OrleansTransactionAbortedException e)
            {
                if (logger.IsVerbose) logger.Verbose($"{transactionInfo.TransactionId} commit aborted: {e}");

                // this exception means we did not commit
                throw e;
            }
            catch (Exception e)
            {
                if (logger.IsVerbose) logger.Verbose($"{transactionInfo.TransactionId} commit failed: {e}");

                // any other exception leaves us unsure about whether we committed
                throw new OrleansTransactionInDoubtException(info.Id, e);
            }

            if (logger.IsVerbose2) logger.Verbose2($"{transactionInfo.TransactionId} commit succeeded");
        }

        public void Abort(ITransactionInfo info, OrleansTransactionAbortedException reason)
        {
            var transactionInfo = (TransactionInfo2)info;

            if (logger.IsVerbose2) logger.Verbose2($"abort {transactionInfo} {reason}");

            var participants = transactionInfo.Participants.Keys.ToList();

            if (! transactionInfo.PrepareMessagesSent)
            {
                // send abort messages to release the locks and roll back any updates
                foreach (var p in participants)
                {
                    p.Handle(new AbortRequest()
                    {
                        TransactionId = transactionInfo.TransactionId,
                    })
                    .Ignore();
                }
            }
            else
            {
                // send early cancel messages (ahead of aborting on recovery or cancel messages by TM)          
                foreach (var p in participants)
                {
                    p.Handle(new CancelRequest()
                    {
                        TimeStamp = transactionInfo.TimeStamp
                    })
                    .Ignore();
                }
            }
        }

        public class HybridLogicalClock
        {
            private DateTime value;

            public DateTime Read()
            {
                lock (this)
                    return (value = new DateTime(Math.Max(value.Ticks + 1, DateTime.UtcNow.Ticks)));
            }

            public DateTime MergeAndRead(DateTime dt)
            {
                lock (this)
                    return (value = new DateTime(Math.Max(Math.Max(value.Ticks + 1, dt.Ticks + 1), DateTime.UtcNow.Ticks)));
            }

        }

        #region vestigial

        // these methods are not used by the per-grain TM implementation

        public long ReadOnlyTransactionId => throw new NotImplementedException();

        public bool IsAborted(long transactionId)
        {
            throw new NotImplementedException();
        }

        #endregion


    }
}
