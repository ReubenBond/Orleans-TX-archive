/*
Project Orleans Cloud Service SDK ver. 1.0
 
Copyright (c) Microsoft Corporation
 
All rights reserved.
 
MIT License

Permission is hereby granted, free of charge, to any person obtaining a copy of this software and 
associated documentation files (the ""Software""), to deal in the Software without restriction,
including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense,
and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so,
subject to the following conditions:

The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED *AS IS*, WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO
THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS
OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT,
TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
*/

﻿namespace Orleans.Runtime
{
    internal class TransactionsStatisticsGroup
    {
        internal static CounterStatistic StartTransactionQueueLength;
        internal static CounterStatistic StartTransactionRequests;
        internal static CounterStatistic StartTransactionCompleted;

        internal static CounterStatistic CommitTransactionQueueLength;
        internal static CounterStatistic CommitTransactionRequests;
        internal static CounterStatistic CommitTransactionCompleted;

        internal static CounterStatistic TransactionsInDoubt;

        internal static CounterStatistic AbortedTransactionsTotal;

        internal static void Init()
        {
            StartTransactionQueueLength = CounterStatistic.FindOrCreate(StatisticNames.TRANSACTIONS_START_QUEUE_LENGTH, false);
            StartTransactionRequests = CounterStatistic.FindOrCreate(StatisticNames.TRANSACTIONS_START_REQUEST);
            StartTransactionCompleted = CounterStatistic.FindOrCreate(StatisticNames.TRANSACTIONS_START_COMPLETED);

            CommitTransactionQueueLength = CounterStatistic.FindOrCreate(StatisticNames.TRANSACTIONS_COMMIT_QUEUE_LENGTH, false);
            CommitTransactionRequests = CounterStatistic.FindOrCreate(StatisticNames.TRANSACTIONS_COMMIT_REQUEST);
            CommitTransactionCompleted = CounterStatistic.FindOrCreate(StatisticNames.TRANSACTIONS_COMMIT_COMPLETED);

            TransactionsInDoubt = CounterStatistic.FindOrCreate(StatisticNames.TRANSACTIONS_COMMIT_IN_DOUBT);

            AbortedTransactionsTotal = CounterStatistic.FindOrCreate(StatisticNames.TRANSACTIONS_ABORT_TOTAL);
        }

        internal static void OnTransactionStartRequest()
        {
            StartTransactionQueueLength.Increment();
            StartTransactionRequests.Increment();
        }

        internal static void OnTransactionStarted()
        {
            StartTransactionQueueLength.DecrementBy(-1);
            StartTransactionCompleted.Increment();
        }

        internal static void OnTransactionStartFailed()
        {
            StartTransactionQueueLength.DecrementBy(-1);
        }

        internal static void OnTransactionCommitRequest()
        {
            CommitTransactionQueueLength.Increment();
            CommitTransactionRequests.Increment();
        }

        internal static void OnTransactionCommitted()
        {
            CommitTransactionQueueLength.DecrementBy(-1);
            CommitTransactionCompleted.Increment();
        }

        internal static void OnTransactionInDoubt()
        {
            CommitTransactionQueueLength.DecrementBy(-1);
            TransactionsInDoubt.Increment();
        }

        internal static void OnTransactionAborted()
        {
            CommitTransactionQueueLength.DecrementBy(-1);
            AbortedTransactionsTotal.Increment();
        }

    }
}
