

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
        private Stopwatch stopwatch = new Stopwatch();

        private HybridLogicalClock clock = new HybridLogicalClock();

        private bool selectTMByBatchSize;

        public TransactionAgent2(
            ILocalSiloDetails siloDetails, 
            ITransactionServiceFactory serviceFactory,
            GlobalConfiguration configuration)
            : base(Constants.TransactionAgentSystemTargetId, siloDetails.SiloAddress)
        {
            logger = LogManager.GetLogger("TransactionAgent");
            this.serviceFactory = serviceFactory;
            selectTMByBatchSize = configuration.Transactions.SelectTMByBatchSize;
        }

        public Task Start()
        {
            stopwatch.Start();

            return Task.CompletedTask;
        }

        public Task<ITransactionInfo> StartTransaction(bool readOnly, TimeSpan timeout)
        {
            var guid = Guid.NewGuid();
            var ts = clock.Read();

            if (logger.IsVerbose2)
            {
                logger.Verbose2($"{stopwatch.Elapsed.TotalMilliseconds:f2} start transaction {guid} at {ts:o}");
            }

            return Task.FromResult<ITransactionInfo>(new TransactionInfo2(guid, ts, ts));
        }

        public async Task Commit(ITransactionInfo info)
        {
            var transactionInfo = (TransactionInfo2)info;

            transactionInfo.TimeStamp = clock.MergeAndRead(transactionInfo.TimeStamp);

            if (logger.IsVerbose2) logger.Verbose2($"{stopwatch.Elapsed.TotalMilliseconds:f2} prepare {transactionInfo}");

            List<ITransactionalResource> writeParticipants = null;
            foreach (var p in transactionInfo.Participants)
            {
                if (p.Value.Writes > 0)
                {
                    if (writeParticipants == null)
                    {
                        writeParticipants = new List<ITransactionalResource>();
                    }
                    writeParticipants.Add(p.Key);
                }
            }          

            if (writeParticipants == null)
            {
                await CommitReadOnlyTransaction(transactionInfo);
            }
            else
            {
                await CommitReadWriteTransaction(transactionInfo, writeParticipants);
            }
        }

        private async Task CommitReadOnlyTransaction(TransactionInfo2 transactionInfo)
        {
            var participants = transactionInfo.Participants;

            var tasks = new List<Task>();
            foreach (var p in participants)
            {
                var prepareRequest = new PrepareRequest()
                {
                    TimeStamp = transactionInfo.TimeStamp,
                    TransactionId = transactionInfo.TransactionId,
                    TransactionManager = null,
                    AccessCount = p.Value,
                };           
                tasks.Add(p.Key.HandleRpc(prepareRequest));
            }
            transactionInfo.PrepareMessagesSent = true;

            try
            {
                // wait for all responses
                await Task.WhenAll(tasks);
            }
            catch (TimeoutException)
            {
                if (logger.IsVerbose) logger.Verbose($"{stopwatch.Elapsed.TotalMilliseconds:f2} timeout {transactionInfo.TransactionId} prepare responses");

                throw new OrleansTransactionAbortedException(transactionInfo.TransactionId.ToString(),
                    "transaction agent timed out waiting for read-only transaction participant responses");
            }
            catch (OrleansTransactionCommitException e)
            {
                if (logger.IsVerbose) logger.Verbose($"{stopwatch.Elapsed.TotalMilliseconds:f2} fail {transactionInfo.TransactionId} prepare response status={e.Status}");

                throw e.ConvertToUserException(transactionInfo.TransactionId.ToString());
            }
            catch (Exception e)
            {
                if (logger.IsVerbose) logger.Verbose($"{stopwatch.Elapsed.TotalMilliseconds:f2} fail {transactionInfo.TransactionId} with {e.GetType().Name}");
                throw;
            }

            if (logger.IsVerbose2) logger.Verbose2($"{stopwatch.Elapsed.TotalMilliseconds:f2} finish (reads only) {transactionInfo.TransactionId}");
        }

        private async Task CommitReadWriteTransaction(TransactionInfo2 transactionInfo, List<ITransactionalResource> writeParticipants)
        {
            var tm = selectTMByBatchSize ? transactionInfo.TMCandidate : writeParticipants[0];
            var participants = transactionInfo.Participants;

            Task tmPrepareAndCommitTask = null;
            foreach (var p in participants)
            {
                if (p.Key.Equals(tm))
                {
                    tmPrepareAndCommitTask = p.Key.HandleRpc(new CommitRequest()
                    {
                        TimeStamp = transactionInfo.TimeStamp,
                        TransactionId = transactionInfo.TransactionId,
                        TransactionManager = tm,
                        AccessCount = p.Value,
                        TotalParticipants = participants.Count,
                        WriteParticipants = writeParticipants,
                    });
                }
                else
                {
                    await p.Key.HandleOneWay(new PrepareRequest()
                    {
                        TimeStamp = transactionInfo.TimeStamp,
                        TransactionId = transactionInfo.TransactionId,
                        TransactionManager = tm,
                        AccessCount = p.Value,
                    }); // returns immediately
                }
            }
            transactionInfo.PrepareMessagesSent = true;

            try
            {
                // wait for the TM to commit the transaction
                await tmPrepareAndCommitTask;
            }
            catch (TimeoutException)
            {
                if (logger.IsVerbose) logger.Verbose($"{stopwatch.Elapsed.TotalMilliseconds:f2} timeout {transactionInfo.TransactionId} TM response");

                throw new OrleansTransactionInDoubtException(transactionInfo.TransactionId.ToString(),
                    "transaction agent timed out waiting for TM response");
            }
            catch(OrleansTransactionCommitException e)
            {
                if (logger.IsVerbose) logger.Verbose($"{stopwatch.Elapsed.TotalMilliseconds:f2} fail {transactionInfo.TransactionId} TM response status={e.Status}");

                // notify participants 
                if (e.Status.DefinitelyAborted())
                {
                    foreach (var p in writeParticipants)
                    {
                        if (!p.Equals(tm))
                        {
                            await p.HandleOneWay(new CancelMessage()
                            {
                                TransactionId = transactionInfo.TransactionId,
                                Status = e.Status,
                                TimeStamp = transactionInfo.TimeStamp
                            });
                        }
                    }
                }

                throw e.ConvertToUserException(transactionInfo.TransactionId.ToString());
            }
            catch (Exception e)
            {
                if (logger.IsVerbose) logger.Verbose($"{stopwatch.Elapsed.TotalMilliseconds:f2} fail {transactionInfo.TransactionId} with {e.GetType().Name}");
                throw;
            }

            if (logger.IsVerbose2) logger.Verbose2($"{stopwatch.Elapsed.TotalMilliseconds:f2} finish {transactionInfo.TransactionId}");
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
                    p.HandleOneWay(new AbortRequest()
                    {
                        TransactionId = transactionInfo.TransactionId,
                    });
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
