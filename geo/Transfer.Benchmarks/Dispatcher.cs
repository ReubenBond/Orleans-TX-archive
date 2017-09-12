using Accounts.Interfaces;
using GeoBenchmarks.Common;
using GeoBenchmarks.Operations;
using Orleans;
using Orleans.Transactions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Transfer.Operations;
using Transfer.Operations.Account;
using Transfer.Operations.Bank;

namespace Transfer.Benchmarks
{
    public enum BenchmarkOperation
    {
        // direct, non-composed operations on grains
        SetBalance,
        GetBalance,
        Deposit,
        Withdrawal,

        // composed operations with no components
        NoOperation,

        // composed operations with one component
        DepositViaBank,

        // composed operations with two components
        Transfer,
        ParallelTransfer,

        // workflows
        LoggedDeposit,

        // pick a random mix
        RandomMix
    }


    public class Dispatcher
    {

        private readonly BaseParameters parameters;
        private readonly Random random;
        private readonly IContext operationsClientContext;

        public Dispatcher(BaseParameters parameters, Random random)
        {
            this.parameters = parameters;
            this.random = random;

            this.operationsClientContext = OperationsClient.GetContext(parameters.Implementation);

            if (parameters.NumAccountBuckets > 0)
            {
                operationsClientContext.Bucketer = new Bucketer()
                {
                    NumBuckets = parameters.NumAccountBuckets
                };
            }
        }

        public async Task<bool> Execute(BenchmarkOperation select, Guid from, Guid to, ITracingRobotContext context)
        {
            
            if (select == BenchmarkOperation.RandomMix)
            {
                int rand = random.Next(1, 100);
                if (rand > 90)
                {
                    select = BenchmarkOperation.ParallelTransfer;
                }
                else if (rand % 2 == 0)
                {
                    select = BenchmarkOperation.Withdrawal;
                }
                else
                {
                    select = BenchmarkOperation.Deposit;
                }
            }

            // trace context of operations
            if (parameters.TraceFlags.Contains(BaseParameters.TraceAllOperations)
                || (parameters.TraceFlags.Contains(BaseParameters.TraceSampledOperations) && random.Next(parameters.OperationTraceSampling) == 0))
            {
                operationsClientContext.TraceContext = context.Id;
            }
            else
            {
                operationsClientContext.TraceContext = null;
            }

            try
            {
                await ExecuteOperation(select, from, to);

                return true;
            }
            catch (OrleansTransactionAbortedException e)
            {
                if (e.InnerException is InsufficientFundsException)
                {
                    return false;
                }
                else
                {
                    throw;
                }
            }
        }


        private async Task ExecuteOperation(BenchmarkOperation select, Guid from, Guid to)
        {
            switch (select)
            {
                case BenchmarkOperation.SetBalance:
                    {
                        var op = new SetBalance
                        {
                            AccountNumber = to,
                            NewBalance = parameters.TransferAmount,
                        };
                        await operationsClientContext.Perform(op);
                        return;
                    }
                case BenchmarkOperation.GetBalance:
                    {
                        var op = new GetBalance
                        {
                            AccountNumber = from,
                        };
                        var balance = await operationsClientContext.Perform(op);
                        return;
                    }
                case BenchmarkOperation.Deposit:
                    {
                        var op = new Deposit
                        {
                            AccountNumber = to,
                            Amount = parameters.TransferAmount,
                        };
                        await operationsClientContext.Perform(op);
                        return;
                    }
                case BenchmarkOperation.Withdrawal:
                    {
                        var op = new Withdrawal
                        {
                            AccountNumber = from,
                            Amount = parameters.TransferAmount,
                        };
                        await operationsClientContext.Perform(op);
                        return;
                    }

                case BenchmarkOperation.NoOperation:
                    {
                        var op = new Operations.Bank.NoOperation
                        {
                            From = from,
                            To = to,
                            Amount = parameters.TransferAmount,
                            RequiredMode = parameters.Mode
                        };
                        await operationsClientContext.Perform(op);
                        return;
                    }

                case BenchmarkOperation.DepositViaBank:
                    {
                        var op = new DepositViaBank
                        {
                            AccountNumber = to,
                            Amount = parameters.TransferAmount,
                            RequiredMode = parameters.Mode
                        };
                        await operationsClientContext.Perform(op);
                        return;
                    }

                case BenchmarkOperation.Transfer:
                    {
                        var op = new Operations.Bank.Transfer
                        {
                            From = from,
                            To = to,
                            Amount = parameters.TransferAmount,
                            RequiredMode = parameters.Mode
                        };
                        await operationsClientContext.Perform(op);
                        return;
                    }
                case BenchmarkOperation.ParallelTransfer:
                    {
                        var op = new Operations.Bank.ParallelTransfer
                        {
                            From = from,
                            To = to,
                            Amount = parameters.TransferAmount,
                            RequiredMode = parameters.Mode
                        };
                        await operationsClientContext.Perform(op);
                        return;
                    }
          

                case BenchmarkOperation.LoggedDeposit:
                    {
                        var op = new LoggedDeposit
                        {
                            To = to,
                            Amount = parameters.TransferAmount,
                            RequiredMode = parameters.Mode
                        };
                        await operationsClientContext.Perform(op);
                        return;
                    }

                default:
                    throw new System.ArgumentException("Invalid benchmark operation.", "parameters.BenchmarkOperation");

            }

        }
    }
}