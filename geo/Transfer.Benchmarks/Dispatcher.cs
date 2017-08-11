using Accounts.Interfaces;
using GeoBenchmarks.Operations;
using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Transfer.Operations.Account;
using Transfer.Operations.Bank;

namespace Transfer.Benchmarks
{
    public enum BenchmarkOperation
    {
        SetBalance,
        Deposit,
        BalanceInquiry,
        LoggedDeposit,
        SetBalanceViaStateless,
        DepositViaStateless,
        BalanceInquiryViaStateless,
        LoggedDepositViaStateless,
        AccountToAccountTransfer,
        ParallelAccountToAccountTransfer,
        NoOperation,
        OperationlessSetBalance,
        DepositWithdrawTransfer,
    }


    public static class Dispatcher
    {
        public static async Task<Tuple<bool, int>> Execute(BenchmarkOperation select, Guid from, Guid to, BaseParameters parameters)
        {
            var operationsClientContext = OperationsClient.GetContext(parameters.Implementation);

            switch (select)
            {
                case BenchmarkOperation.AccountToAccountTransfer:
                    {
                        var op = new AccountToAccountTransfer
                        {
                            From = from,
                            To = to,
                            Amount = parameters.TransferAmount
                        };
                        return await operationsClientContext.Perform(op);
                    }
                case BenchmarkOperation.SetBalance:
                case BenchmarkOperation.SetBalanceViaStateless:
                    {
                        var op = new Transfer.Operations.Bank.SetBalance
                        {
                            To = to,
                            Amount = parameters.TransferAmount,
                            IsTransactional = (select == BenchmarkOperation.SetBalanceViaStateless)
                        };
                        return await operationsClientContext.Perform(op);
                    }
                case BenchmarkOperation.Deposit:
                case BenchmarkOperation.DepositViaStateless:
                    {
                        var op = new Transfer.Operations.Bank.Deposit
                        {
                            To = to,
                            Amount = parameters.TransferAmount,
                            IsTransactional = (select == BenchmarkOperation.DepositViaStateless)
                        };
                        return await operationsClientContext.Perform(op);
                    }
                case BenchmarkOperation.LoggedDeposit:
                case BenchmarkOperation.LoggedDepositViaStateless:
                    {
                        var op = new Transfer.Operations.Bank.LoggedDeposit
                        {
                            To = to,
                            Amount = parameters.TransferAmount,
                            IsTransactional = (select == BenchmarkOperation.LoggedDepositViaStateless)
                        };
                        return await operationsClientContext.Perform(op);
                    }
                case BenchmarkOperation.BalanceInquiry:
                case BenchmarkOperation.BalanceInquiryViaStateless:
                    {
                        var op = new Transfer.Operations.Bank.BalanceInquiry
                        {
                            AccountNumber = from,
                            IsTransactional = (select == BenchmarkOperation.BalanceInquiryViaStateless)
                        };
                        return await operationsClientContext.Perform(op);
                    }
                case BenchmarkOperation.ParallelAccountToAccountTransfer:
                    {
                        var op = new ParallelAccountToAccountTransfer
                        {
                            From = from,
                            To = to,
                            Amount = parameters.TransferAmount
                        };
                        return await operationsClientContext.Perform(op);
                    }
                case BenchmarkOperation.NoOperation:
                    {
                        var op = new NoOperation
                        {
                            From = from,
                            To = to,
                            Amount = parameters.TransferAmount
                        };
                        return await operationsClientContext.Perform(op);
                    }
                case BenchmarkOperation.DepositWithdrawTransfer:
                    {
                        var op = new DepositWithdrawTransfer
                        {
                            From = from,
                            To = to,
                            Amount = parameters.TransferAmount
                        };
                        return await operationsClientContext.Perform(op);
                    }
                case BenchmarkOperation.OperationlessSetBalance:

                    if (parameters.Implementation == GrainImplementations.TransactionalJournaledState)
                    {
                        var Bank = GrainClient.GrainFactory.GetGrain<IBankGrain>(0);
                        await Bank.TransactionalSetBalance(to, parameters.TransferAmount);
                        return new Tuple<bool, int>(true, parameters.TransferAmount);
                    }
                    else if (parameters.Implementation == GrainImplementations.Grain)
                    {
                        var Bank = GrainClient.GrainFactory.GetGrain<IBankGrain>(0);
                        await Bank.SetBalance(to, parameters.TransferAmount);
                        return new Tuple<bool, int>(true, parameters.TransferAmount);
                    }
                    else
                    {
                        throw new System.ArgumentException("Invalid grain implementation.", "parameters.Implementation");
                    }

                default:
                    throw new System.ArgumentException("Invalid benchmark operation.", "parameters.BenchmarkOperation");

            }
        }
    }
}