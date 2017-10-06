using Orleans.EventSourcing.CustomStorage;
using Orleans.Facet;
using Orleans.Runtime;
using Orleans.Transactions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Orleans.EventSourcing.Transactions
{


    public partial class TransactionalJournaledState2<TState, TOperation> :
          ITransactionalResource,
          ITransactionalJournaledState2<TState, TOperation>,
          IConfigurableTransactionalJournaledState,
          IGrainBinder,
          ICustomStorageInterface<StorageModel2<TState, TOperation>, StorageModel2<TState, TOperation>.IEvent>

          where TState : class, new()
    {
        private LockGroup currentGroup = null;

        private const int maxGroupSize = 20;

        // group of non-conflicting transactions collectively acquiring/releasing the lock
        private class LockGroup : Dictionary<Guid, Record>
        {
            public int FillCount;
            public List<Task> Tasks; // the tasks for executing the waiting operations
            public LockGroup Next; // queued-up transactions waiting to acquire lock
        }

        private class Record : List<TOperation>
        {
            public List<TOperation> Events;
            public DateTime Priority;
            public DateTime Deadline;
            
            public void AddRead(TOperation op) {
                this.Add(op);
            }
            public void AddWrite(TOperation op) {
                if (Events == null) Events = new List<TOperation>(1);
                Events.Add(op);
            }

            public IEnumerable<TOperation> Reads => this;
            public IEnumerable<TOperation> Writes => Events ?? Enumerable.Empty<TOperation>();

            public int NumberReads => this.Count;
            public int NumberWrites => Events == null ? 0 : Events.Count;

            public Record() : base(1) { }
        }

        private bool HasConflict(TOperation operation, bool isRead, DateTime priority, Guid transactionId, LockGroup group, out bool resolvable)
        {
            bool foundResolvableConflicts = false;

            foreach (var kvp in group)
            {
                if (kvp.Key != transactionId)
                {
                    if (isRead && kvp.Value.NumberWrites == 0)
                    {
                        continue;
                    }
                    if (kvp.Value.NumberWrites > 0)
                    {
                        foreach (var op in kvp.Value.Writes)
                        {
                            if (!OperationSemantics.AreIndependent(operation, op))
                            {
                                if (priority > kvp.Value.Priority)
                                {
                                    resolvable = false;
                                    return true;
                                }
                                else
                                {
                                    foundResolvableConflicts = true;
                                }
                            }
                        }
                    }
                    if (!isRead)
                    {
                        foreach (var op in kvp.Value.Reads)
                        {
                            if (!OperationSemantics.AreIndependent(operation, op))
                            {
                                if (priority > kvp.Value.Priority)
                                {
                                    resolvable = false;
                                    return true;
                                }
                                else
                                {
                                    foundResolvableConflicts = true;
                                }
                            }
                        }
                    }
                }
            }

            resolvable = foundResolvableConflicts;
            return foundResolvableConflicts;
        }

        private IEnumerable<Guid> Conflicts(TOperation operation, Guid transactionId, LockGroup group)
        {
            foreach (var kvp in group)
            {
                if (kvp.Key != transactionId)
                {
                    foreach (var op in kvp.Value.Writes)
                    {
                        if (!OperationSemantics.AreIndependent(operation, op))
                        {
                            yield return kvp.Key;
                        }
                    }
                    foreach (var op in kvp.Value.Reads)
                    {
                        if (!OperationSemantics.AreIndependent(operation, op))
                        {
                            yield return kvp.Key;
                        }
                    }
                }
            }
        }

        private bool Find(Guid guid, TOperation operation, bool isRead, out LockGroup group, out Record record)
        {
            if (currentGroup == null)
            {
                group = currentGroup = new LockGroup();
                record = null;
                return false;
            }
            else
            {
                group = null;
                var pos = currentGroup;

                while (true)
                {
                    if (pos.TryGetValue(guid, out record))
                    {
                        group = pos;
                        return true;
                    }

                    // if we have not found a place to insert this op yet, and there is room, and no conflicts, use this one
                    if (group == null
                        && pos.FillCount < maxGroupSize
                        && !HasConflict(operation, isRead, DateTime.MaxValue, guid, pos, out var resolvable))
                    {
                        group = pos;
                    }

                    if (pos.Next == null) // we did not find this tx.
                    {
                        // add a new empty group to insert this tx, if we have not found one yet
                        if (group == null)
                        {
                            group = pos.Next = new LockGroup();
                        }

                        return false;
                    }

                    pos = pos.Next;
                }
            }
        }
    

        // blocks until the given operation for this transaction can be executed.
        private Task<TResult> ScheduleOperation<TResult>(Guid transactionId, DateTime priority,
                                   AccessCounter counter, TOperation operation, bool isRead, 
                                   Task<TResult> task)
        {
            // search active transactions
            if (Find(transactionId, operation, isRead, out var group, out var record))
            {
                // check if we lost some reads or writes already
                if (counter.Reads > record.NumberReads || counter.Writes > record.NumberWrites)
                {
                    throw new OrleansBrokenTransactionLockException(transactionId.ToString(), "when re-entering lock");
                }

                // check if the operation conflicts with other transactions in the group
                if (HasConflict(operation, isRead, priority, transactionId, group, out var resolvable))
                {
                    if (!resolvable)
                    {
                        throw new OrleansTransactionLockUpgradeException(transactionId.ToString());
                    }
                    else
                    {
                        // rollback all conflicts
                        var conflicts = Conflicts(operation, transactionId, group).ToList();

                        foreach(var r in conflicts)
                        {
                            Rollback(r, "wait-die on conflict");
                        }
                    }
                }
            }
            else
            {
                // check if we were supposed to already hold this lock
                if (counter.Reads + counter.Writes > 0)
                {
                    throw new OrleansBrokenTransactionLockException(transactionId.ToString(), "when trying to re-enter lock");
                }

                // if this is a freshly created group, and already current, start a lock timeout
                if (group == currentGroup && group.FillCount == 0)
                {
                    LockBreaker(currentGroup).Ignore();
                }

                // create a new record for this transaction
                record = new Record() {
                    Priority = priority,
                    Deadline = DateTime.UtcNow + LockAcquireTimeout
                };

                group.Add(transactionId, record);
                group.FillCount++;
            }

            if (isRead)
            {
                record.AddRead(operation);
            }
            else
            {
                record.AddWrite(operation);
            }

            if (group != currentGroup)
            {
                // task will be executed once its group acquires the lock

                if (group.Tasks == null)
                    group.Tasks = new List<Task>();

                group.Tasks.Add(task);

                if (logger.IsVerbose2)
                    logger.Verbose2($"{logIdentity} enter-lock-queue {transactionId}");
            }
            else
            {
                if (logger.IsVerbose2)
                    logger.Verbose2($"{logIdentity} enter-lock {transactionId}");

                // make sure we have a current cached state
                if (cachedCurrentState == null)
                {
                    cachedCurrentState = ConstructMutableVersion(storageModel.StableState, EventsInCommitQueue());
                }

                // execute task right now
                task.RunSynchronously();
            }

            return task;
        }

        private static readonly Task<Status> okTask = Task.FromResult(Status.Ok);

        // blocks until the this transaction can enter the commit queue
        private Task<Status> EnterCommit(PrepareRequest request, out List<TOperation> writes)
        {
            writes = null;
            Record record;

            // check if we still have the lock
            if (currentGroup == null || !currentGroup.TryGetValue(request.TransactionId, out record))
            {
                return Task.FromResult(Status.BrokenLock);
            }

            // check if the read and write count matches up
            if (record.NumberReads != request.AccessCount.Reads
                   || record.NumberWrites != request.AccessCount.Writes)
            {
                Rollback(request.TransactionId, "access count mismatch on prepare");

                return Task.FromResult(Status.LockValidationFailed);
            }

            if (logger.IsVerbose)
                logger.Verbose($"{logIdentity} release-lock {request.TransactionId} {request.TimeStamp:o}");

            currentGroup.Remove(request.TransactionId);

            writes = record.Events;

            return okTask;
        }


        private void WakeUpWaiters()
        {
            if (currentGroup == null || currentGroup.Count != 0)
                return;

            var now = DateTime.UtcNow;

            do
            {
                currentGroup = currentGroup.Next;

                if (currentGroup == null)
                    return;

                // discard expired waiters that have no chance to succeed
                // because they have been waiting for the lock for a longer timespan than the 
                // total transaction timeout
                List<Guid> expiredWaiters = null;
                foreach (var kvp in currentGroup)
                {
                    if (now > kvp.Value.Deadline)
                    {
                        if (expiredWaiters == null)
                            expiredWaiters = new List<Guid>();
                        expiredWaiters.Add(kvp.Key);

                        if (logger.IsVerbose2)
                            logger.Verbose2($"{logIdentity} expire-lock-waiter {kvp.Key}");
                    }
                    else
                    {
                        if (logger.IsVerbose2)
                            logger.Verbose2($"{logIdentity} enter-lock {kvp.Key}");
                    }
                }

                if (expiredWaiters != null)
                {
                    foreach (var guid in expiredWaiters)
                    {
                        currentGroup.Remove(guid);
                    }
                }

                // execute all the waiting tasks
                if (currentGroup.Tasks != null)
                {
                    // make sure we have a current cached state
                    if (cachedCurrentState == null)
                    {
                        cachedCurrentState = ConstructMutableVersion(storageModel.StableState, EventsInCommitQueue());
                    }

                    foreach (var t in currentGroup.Tasks)
                    {
                        t.RunSynchronously();
                    }
                }

                // if there is no one left, keep going to the next group

            } while (currentGroup.Count == 0);


            // start a timeout for the lock
            LockBreaker(currentGroup).Ignore();
        }

        private async Task LockBreaker(LockGroup group)
        {
            await Task.Delay(LockTimeout);

            if (currentGroup == group)
            {
                var txlist = string.Join(",", group.Keys.Select(g => g.ToString()));

                logger.Warn(555, $"{logIdentity} break-lock timeout for {group.Count} transactions {txlist}");

                AbortExecutingTransactions("after lock timeout");

                WakeUpWaiters();
            }
        }

        // aborts all executing transactions
        private void AbortExecutingTransactions(string indication)
        {
            cachedCurrentState = null;

            if (currentGroup != null)
            {

                if (logger.IsVerbose2)
                    foreach(var kvp in currentGroup)
                        logger.Verbose2($"{logIdentity} break-lock {indication} for transaction {kvp.Key}");

                currentGroup.Clear();
            }
        }

        // aborts transaction, if still active
        private void Rollback(Guid guid, string indication)
        {
            // no-op if the transaction never happened or already rolled back
            if (currentGroup == null || !currentGroup.TryGetValue(guid, out var record))
            {
                return;
            }

            if (logger.IsVerbose2)
                logger.Verbose2($"{logIdentity} break-lock {indication} for transaction {guid}");

            // remove record for this transaction
            currentGroup.Remove(guid);

            // if the transaction contained any writes, we must invalidate the cached state
            if (record.NumberWrites > 0)
            {
                cachedCurrentState = null;
            }         
        }

    
    }

     
}
