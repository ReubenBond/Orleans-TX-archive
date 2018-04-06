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
        // the linked list of lock groups
        // the head is the group that contains the transactions currently inside the lock stage
        // the tail contains the transactions that are in the waiting stage
        private LockGroup currentGroup = null;
        private const int maxGroupSize = 200; // for fairness, groups must have limited size

        // cache the last known minimum so we don't have to recompute it as much
        //private DateTime cachedMin = DateTime.MaxValue;
        //private Guid cachedMinId;

        // group of non-conflicting transactions collectively acquiring/releasing the lock
        private class LockGroup : Dictionary<Guid, TransactionRecord<TOperation>>
        {
            public int FillCount;
            public List<Task> Tasks; // the tasks for executing the waiting operations
            public LockGroup Next; // queued-up transactions waiting to acquire lock
            public DateTime? Deadline;
            public List<TransactionRecord<TOperation>.LockUpgrade> UpgradeCandidates;
        }

        // blocks until the given operation for this transaction can be executed.
        private Task<TResult> EnterLock<TResult>(Guid transactionId, DateTime priority,
                                   AccessCounter counter, TOperation operation, bool isRead,
                                   Task<TResult> task)
        {
            // search active transactions
            if (Find(transactionId, operation, isRead, out var group, out var record))
            {
                // check if we lost some reads or writes already
                if (counter.Reads > record.NumberReads || counter.Writes > record.NumberWrites)
                {
                    throw new OrleansBrokenTransactionLockException(transactionId.ToString(), $"when re-entering lock info={counter.Reads},{counter.Writes} record={record.NumberReads},{record.NumberWrites}");
                }

                // check if the operation conflicts with other transactions in the group
                if (HasConflict(operation, isRead, transactionId, group, out var conflict))
                {
                    record.IsBlocked = true;
                    AddBlockedUpgrade(conflict, new TransactionRecord<TOperation>.LockUpgrade()
                    {
                        Operation = operation,
                        IsRead = isRead,
                        Task = task,
                        Record = record
                    });

                    WakeUpWaiters(); // blocking this may have released a lock-exit

                    return task;
                }
            }
            else
            {
                // check if we were supposed to already hold this lock
                if (counter.Reads + counter.Writes > 0)
                {
                    throw new OrleansBrokenTransactionLockException(transactionId.ToString(), "when trying to re-enter lock");
                }

                // create a new record for this transaction
                record = new TransactionRecord<TOperation>()
                {
                    Id = transactionId,
                    Priority = priority,
                    Deadline = DateTime.UtcNow + LockAcquireTimeout
                };

                group.Add(transactionId, record);
                group.FillCount++;

                if (logger.IsVerbose2)
                {
                    if (group == currentGroup)
                        logger.Verbose2($"{logIdentity} enter-lock {transactionId} fc={group.FillCount}");
                    else
                        logger.Verbose2($"{logIdentity} enter-lock-queue {transactionId} fc={group.FillCount}");
                }
            }

            if (group != currentGroup)
            {
                // task will be executed once its group acquires the lock

                if (group.Tasks == null)
                    group.Tasks = new List<Task>();

                group.Tasks.Add(task);

                record.AddOperation(operation, isRead);
            }
            else
            {
                // start or update the lock deadline
                UpdateDeadline(currentGroup);

                // make sure we have a current cached state
                if (cachedCurrentState == null)
                {
                    cachedCurrentState = ConstructMutableVersion(storageModel.StableState, EnumerateEventsSinceStableVersion(includeEventsInLock: true));
                }

                record.AddOperation(operation, isRead);

                // execute task right now (CAUTION: this may continue to execute other stuff inline)
                task.RunSynchronously();

                // look at exception to avoid UnobservedException
                var ignore = task.Exception;
            }        

            return task;
        }

        private void TryLockUpgrades()
        {
            var candidates = currentGroup.UpgradeCandidates;

            currentGroup.UpgradeCandidates = null;

            foreach (var u in candidates)
            {
                // check if the operation conflicts with other transactions in the group
                if (HasConflict(u.Operation, u.IsRead, u.Record.Id, currentGroup, out var conflict))
                {
                    AddBlockedUpgrade(conflict, u);
                }
                else
                {
                    u.Record.IsBlocked = false;

                    if (logger.IsVerbose2)
                    {
                        logger.Verbose2($"{logIdentity} upgrading {u.Record.Id} isread={u.IsRead} {u.Record.NumberReads},{u.Record.NumberWrites}");
                    }

                    // make sure we have a current cached state
                    if (cachedCurrentState == null && currentGroup.ContainsKey(u.Record.Id))
                    {
                        cachedCurrentState = ConstructMutableVersion(storageModel.StableState, EnumerateEventsSinceStableVersion(includeEventsInLock: true));
                    }

                    // add to record
                    u.Record.AddOperation(u.Operation, u.IsRead);

                    // execute task right now (CAUTION: this may continue to execute other stuff inline)
                    u.Task.RunSynchronously();

                    // look at exception to avoid UnobservedException
                    var ignore = u.Task.Exception;
                }
            }
        }



        // tries to find the transaction, either in the lock or waiting stages
        // return 
        private bool Find(Guid guid, TOperation operation, bool isRead, out LockGroup group, out TransactionRecord<TOperation> record)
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
                        && !HasConflict(operation, isRead, guid, pos, out var conflict))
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


        private bool HasConflict(TOperation operation, bool isRead, Guid transactionId, LockGroup group, out TransactionRecord<TOperation> conflict)
        {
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
                                conflict = kvp.Value;
                                return true;
                            }
                        }
                    }
                    if (!isRead)
                    {
                        foreach (var op in kvp.Value.Reads)
                        {
                            if (!OperationSemantics.AreIndependent(operation, op))
                            {
                                conflict = kvp.Value;
                                return true;
                            }
                        }
                    }
                }
            }
            conflict = null;
            return false;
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



        private bool ValidateLock(PrepareRequest request, out Status status, out TransactionRecord<TOperation> record)
        {
            if (currentGroup == null || !currentGroup.TryGetValue(request.TransactionId, out record))
            {
                record = new TransactionRecord<TOperation>()
                {
                    Id = request.TransactionId
                };
                status = Status.BrokenLock;
                return false;
            }
            else if (record.NumberReads != request.AccessCount.Reads
                   || record.NumberWrites != request.AccessCount.Writes)
            {
                Rollback(request.TransactionId, "access count mismatch on prepare", true);

                status = Status.LockValidationFailed;
                return false;
            }
            else
            {
                status = Status.Ok;
                return true;
            }
        }

        // called whenever the lock group has shrunk, or lock timestamps have changed, and may thereby allow
        // waiting lock groups to enter the lock, or prepared records to exit the lock
        private void WakeUpWaiters()
        {
            while (currentGroup != null)
            {
                // check if there are any group members that are ready to exit the lock
                if (currentGroup.Count != 0)
                {
                    if (LockExits(out var single, out var multiple))
                    {
                        if (single != null)
                        {
                            EnqueueCommit(single);
                        }
                        else if (multiple != null)
                        {
                            foreach (var r in multiple)
                            {
                                EnqueueCommit(r);
                            }
                        }

                        storageWorker.Notify();
                    }            
                }
  
                if (currentGroup == null)
                {
                    return; 
                }

                if (currentGroup.UpgradeCandidates != null)
                {
                    TryLockUpgrades();

                    continue;
                }

                if (currentGroup.Count > 0)
                {
                    return;
                }

                // the lock is empty, a new group can enter

                currentGroup = currentGroup.Next;

                if (currentGroup == null)
                {
                    return;
                }

                if (logger.IsVerbose2)
                    logger.Verbose2($"{logIdentity} lock groupsize={currentGroup.Count}");

                // discard expired waiters that have no chance to succeed
                // because they have been waiting for the lock for a longer timespan than the 
                // total transaction timeout
                var now = DateTime.UtcNow;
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

                // if we don't have a cached state, create one from all the events in the commit queue
                if (currentGroup.Count > 0 && cachedCurrentState == null)
                {
                    cachedCurrentState = ConstructMutableVersion(storageModel.StableState, EnumerateEventsSinceStableVersion(includeEventsInLock: false));
                }

                // execute all the read and update tasks
                if (currentGroup.Tasks != null)
                {
                    foreach (var t in currentGroup.Tasks)
                    {
                        t.RunSynchronously();
                        // look at exception to avoid UnobservedException
                        var ignore = t.Exception;
                    }
                }

                // start a timeout for the lock
                UpdateDeadline(currentGroup);

            };
        }

        private void UpdateDeadline(LockGroup group)
        {
            var now = DateTime.UtcNow;

            bool taskrunning = group.Deadline.HasValue;

            group.Deadline = now + LockTimeout;

            if (!taskrunning)
            {
                LockBreaker(group).Ignore();
            }
        }

        private async Task LockBreaker(LockGroup group)
        {
            await Task.Delay(LockTimeout);

            // if the lock is still held by this group, expire it:
            // abort all transactions in the group
            while (currentGroup == group)
            {
                var now = DateTime.UtcNow;

                if (group.Deadline > now)
                {
                    //if (cachedMin == DateTime.MaxValue)
                    //{
                        await Task.Delay(group.Deadline.Value - now);
                    //}
                    //else if (currentGroup.TryGetValue(cachedMinId, out var record)
                    //         && record.Timestamp + LockTimeout < now)
                    //{
                    //    Rollback(record.Id, "after lock timeout", true);
                    //
                    //    WakeUpWaiters();
                    //}
                    //else
                    //{
                    //    await Task.Delay(record.Timestamp + LockTimeout - now);
                    //}

                    continue;
                }

                var txlist = string.Join(",", group.Keys.Select(g => g.ToString()));

                logger.Warn(555, $"{logIdentity} break-lock timeout for {group.Count} transactions {txlist}");

                AbortExecutingTransactions("after lock timeout");

                WakeUpWaiters();
            }
        }
    

        private bool LockExits(out TransactionRecord<TOperation> single, out List<TransactionRecord<TOperation>> multiple)
        {
             single = null;
             multiple = null;

            // fast-path the one-element case
            if (currentGroup.Count == 1)
            {
                var kvp = currentGroup.First();
                if (kvp.Value.Role == CommitRole.NotYetDetermined) // has not received commit from TA
                {
                    return false;
                }
                else
                {
                    single = kvp.Value;

                    currentGroup.Remove(single.Id);

                    if (logger.IsVerbose2)
                        logger.Verbose2($"{logIdentity} exit-lock {single.Id} {single.Timestamp:o}");

                    CollectUpgradeCandidates(ref single.Blocks, ref currentGroup.UpgradeCandidates);
                    
                    return true;
                }
            }
            else
            {
                // find the current minimum, if we don't have a valid cache of it
                //if (cachedMin == DateTime.MaxValue
                //    || !currentGroup.TryGetValue(cachedMinId, out var record)
                 //   || record.Role != CommitRole.NotYetDetermined
                 //   || record.IsBlocked
                 //   || record.Timestamp != cachedMin)
                //{

                //    if (logger.IsVerbose2 && cachedMin != DateTime.MaxValue)
                //        logger.Verbose2($"{logIdentity} unblock-exit {cachedMinId}");

                //    cachedMin = DateTime.MaxValue;
                //    foreach (var kvp in currentGroup)
                //    {
                //        if (kvp.Value.Role == CommitRole.NotYetDetermined  // has not received commit from TA
                //           && !kvp.Value.IsBlocked // blocked ops will always have commit timestamp larger than now
                //           && cachedMin > kvp.Value.Timestamp)
                //        {
                //            cachedMin = kvp.Value.Timestamp;
                //            cachedMinId = kvp.Key;
                //        }
                //    }

                //    if (logger.IsVerbose2 && cachedMin != DateTime.MaxValue)
                //        logger.Verbose2($"{logIdentity} block-exit {cachedMinId} {cachedMin:o}");
                //}

                // find released entries
                foreach (var kvp in currentGroup)
                {
                    if (kvp.Value.Role != CommitRole.NotYetDetermined) // ready to commit
                    {
                        //if (kvp.Value.Timestamp < cachedMin)
                        //{
                            if (multiple == null)
                            {
                                multiple = new List<TransactionRecord<TOperation>>();
                            }
                            multiple.Add(kvp.Value);
                        //}
                    }
                }

                if (multiple == null)
                {
                    return false;
                }
                else
                {
                    multiple.Sort(Comparer);

                    for (int i = 0; i < multiple.Count; i++)
                    {
                        currentGroup.Remove(multiple[i].Id);

                        if (logger.IsVerbose2)
                            logger.Verbose2($"{logIdentity} exit-lock ({i}/{multiple.Count}) {multiple[i].Id} {multiple[i].Timestamp:o}");

                        CollectUpgradeCandidates(ref multiple[i].Blocks, ref currentGroup.UpgradeCandidates);
                    }


                    return true;
                }
            }
        }

        private static int Comparer(TransactionRecord<TOperation> a, TransactionRecord<TOperation> b)
        {
            return a.Timestamp.CompareTo(b.Timestamp);
        }

        private void CollectUpgradeCandidates(ref List<TransactionRecord<TOperation>.LockUpgrade> src, ref List<TransactionRecord<TOperation>.LockUpgrade> dest)
        {
            if (src != null)
            {
                if (dest == null)
                {
                    dest = src;
                }
                else
                {
                    dest.AddRange(src);
                }

                if (logger.IsVerbose2)
                {
                    foreach(var x in src)
                     logger.Verbose2($"{logIdentity} NotBlockedOn {x.Record.Id}");
                }

                src = null;
            }
        }
        private void AddBlockedUpgrade(TransactionRecord<TOperation> conflict, TransactionRecord<TOperation>.LockUpgrade upgrade)
        {
            if (conflict.Blocks == null)  
            {
               conflict.Blocks = new List<TransactionRecord<TOperation>.LockUpgrade>();
            }
            conflict.Blocks.Add(upgrade);

            if (logger.IsVerbose2)
                logger.Verbose2($"{logIdentity} NowBlockedOn {upgrade.Record.Id}->{conflict.Id}");
        }

        // aborts all executing transactions
        private void AbortExecutingTransactions(string indication)
        {
            cachedCurrentState = null;

            if (currentGroup != null)
            {
                foreach (var kvp in currentGroup)
                {
                    if (logger.IsVerbose2)
                        logger.Verbose2($"{logIdentity} break-lock {indication} for transaction {kvp.Key}");

                    CollectUpgradeCandidates(ref kvp.Value.Blocks, ref currentGroup.UpgradeCandidates);

                    NotifyOfAbort(kvp.Value, Status.BrokenLock);
                }

                currentGroup.Clear();     
            }
        }



        // aborts transaction, if still active
        private void Rollback(Guid guid, string indication, bool notify)
        {
            // no-op if the transaction never happened or already rolled back
            if (currentGroup == null || !currentGroup.TryGetValue(guid, out var record))
            {
                return;
            }

            if (logger.IsVerbose2)
                logger.Verbose2($"{logIdentity} break-lock {indication} for transaction {guid}");

            // notify remote listeners
            if (notify)
            {
                NotifyOfAbort(record, Status.BrokenLock);
            }

            CollectUpgradeCandidates(ref record.Blocks, ref currentGroup.UpgradeCandidates);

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
