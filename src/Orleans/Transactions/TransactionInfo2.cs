
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.Remoting.Messaging;
using Orleans.Concurrency;
using Orleans.Serialization;
using System.Linq;

namespace Orleans.Transactions
{
    [Serializable]
    public class TransactionInfo2 : ITransactionInfo
    {
        public TransactionInfo2(Guid id, DateTime timeStamp, bool readOnly = false)
        {
            TransactionId = id;
            IsReadOnly = readOnly;
            IsAborted = false;
            PendingCalls = 0;
            Participants = new Dictionary<ITransactionalResource, AccessCounter>();
            TimeStamp = timeStamp;
            TMCandidate = null;
            TMBatchSize = 0;
        }


        private static AccessCounter OneRead = new AccessCounter() { Reads = 1 };
        private static AccessCounter OneWrite = new AccessCounter() { Writes = 1 };

        /// <summary>
        /// Constructor used when TransactionInfo is transferred to a request
        /// </summary>
        /// <param name="other"></param>
        public TransactionInfo2(TransactionInfo2 other)
        {
            TransactionId = other.TransactionId;
            IsReadOnly = other.IsReadOnly;
            IsAborted = other.IsAborted;
            PendingCalls = 0;
            Participants = new Dictionary<ITransactionalResource, AccessCounter>();
            TimeStamp = other.TimeStamp;
            TMCandidate = other.TMCandidate;
            TMBatchSize = other.TMBatchSize;
        }

        public ITransactionInfo Fork()
        {
            return new TransactionInfo2(this);
        }

        public string Id => TransactionId.ToString();

        public Guid TransactionId { get; }

        public DateTime TimeStamp { get; set; }

        public ITransactionalResource TMCandidate { get; set; }

        public int TMBatchSize { get; set; }

        public bool IsReadOnly { get; }

        public bool IsAborted { get; set; }

        public bool PrepareMessagesSent { get; set; }


        public int PendingCalls { get; set; }

        // counts how many writes were done per each accessed resource
        // zero means the resource was only read
        public Dictionary<ITransactionalResource, AccessCounter> Participants { get; }

        public void Join(ITransactionInfo x)
        {
            var other = (TransactionInfo2)x;

            if (TransactionId != other.TransactionId)
            {
                IsAborted = true;
                // TODO: freak out
            }

            if (other.IsAborted)
            {
                IsAborted = true;
            }

            // Take sum of write counts
            foreach (var grain in other.Participants.Keys)
            {
                if (!Participants.ContainsKey(grain))
                {
                    Participants[grain] = other.Participants[grain];
                }
                else
                {
                    Participants[grain] += other.Participants[grain];
                }
            }

            // take max of timestamp
            if (TimeStamp < other.TimeStamp)
                TimeStamp = other.TimeStamp;

            // take the TM candidate with the larger batchsize
            if (TMCandidate == null || other.TMBatchSize > TMBatchSize)
            {
                TMCandidate = other.TMCandidate;
                TMBatchSize = other.TMBatchSize;
            }
        }


        public void RecordRead(ITransactionalResource transactionalResource, DateTime minTime)
        {
            if (!Participants.ContainsKey(transactionalResource))
            {
                Participants[transactionalResource] = OneRead;
            }
            else
            {
                Participants[transactionalResource] += OneRead;
            }

            if (minTime > TimeStamp)
            {
                TimeStamp = minTime;
            }
        }

        public void RecordWrite(ITransactionalResource transactionalResource, DateTime minTime)
        {
            if (!Participants.ContainsKey(transactionalResource))
            {
                Participants[transactionalResource] = OneWrite;
            }
            else
            {
                Participants[transactionalResource] += OneWrite;
            }

            if (minTime > TimeStamp)
            {
                TimeStamp = minTime;
            }
        }

        /// <summary>
        /// For verbose tracing and debugging.
        /// </summary>
        public override string ToString()
        {
            return string.Join("",
                $"{TransactionId} {TimeStamp:o}",
                (IsReadOnly ? " RO" : ""),
                (IsAborted ? " Aborted" : ""),
                $" {{{string.Join(" ", Participants.Select(kvp => $"{kvp.Key.ToShortString()}:{kvp.Value.Reads},{kvp.Value.Writes}"))}}}",
                TMCandidate != null ? $" TM={TMCandidate.ToShortString()}({TMBatchSize})" : ""
            );
        }
    }

    [Serializable]
    public struct AccessCounter
    {
        public int Reads;
        public int Writes;

        public static AccessCounter operator +(AccessCounter c1, AccessCounter c2)
        {
            return new AccessCounter { Reads = c1.Reads + c2.Reads, Writes = c1.Writes + c2.Writes };
        }

    }

    [Serializable]
    [Immutable]
    public struct TransactionalResourceVersion2 :
    IEquatable<TransactionalResourceVersion2>,
    IComparable<TransactionalResourceVersion2> 
    {
        public DateTime TimeStamp { get; private set; }
        public int WriteNumber { get; private set; }

        public static TransactionalResourceVersion2 Create(DateTime timeStamp, int writeNumber)
        {
            return new TransactionalResourceVersion2
            {
                TimeStamp = timeStamp,
                WriteNumber = writeNumber
            };
        }

        public int CompareTo(TransactionalResourceVersion2 other)
        {
            var result = TimeStamp.CompareTo(other.TimeStamp);
            if (result == 0)
            {
                result = WriteNumber.CompareTo(other.WriteNumber);
            }
            return result;
        }

        public override string ToString()
        {
            return $"{TimeStamp}#{WriteNumber}";
        }

        public static bool TryParse(string source, out TransactionalResourceVersion2 version)
        {
            try
            {
                var pos = source.IndexOf('#');
                version = new TransactionalResourceVersion2
                {
                    TimeStamp = DateTime.Parse(source.Substring(0, pos)),
                    WriteNumber = int.Parse(source.Substring(pos + 1))
                };
                return true;
            }
            catch (Exception)
            {
                version = default(TransactionalResourceVersion2);
                return false;
            }
        }

        public static TransactionalResourceVersion2 Parse(string source)
        {
            TransactionalResourceVersion2 result;
            if (!TryParse(source, out result))
                throw new FormatException($"cannot convert to {nameof(TransactionalResourceVersion)}: {source}");

            return result;
        }

        #region operators

        public static bool operator >(TransactionalResourceVersion2 operand1, TransactionalResourceVersion2 operand2)
        {
            return operand1.CompareTo(operand2) > 0;
        }

        // Define the is less than operator.
        public static bool operator <(TransactionalResourceVersion2 operand1, TransactionalResourceVersion2 operand2)
        {
            return operand1.CompareTo(operand2) < 0;
        }

        // Define the is greater than or equal to operator.
        public static bool operator >=(TransactionalResourceVersion2 operand1, TransactionalResourceVersion2 operand2)
        {
            return operand1.CompareTo(operand2) >= 0;
        }

        // Define the is less than or equal to operator.
        public static bool operator <=(TransactionalResourceVersion2 operand1, TransactionalResourceVersion2 operand2)
        {
            return operand1.CompareTo(operand2) <= 0;
        }

        // Define the equal operator.
        public static bool operator ==(TransactionalResourceVersion2 operand1, TransactionalResourceVersion2 operand2)
        {
            return operand1.CompareTo(operand2) == 0;
        }

        // Define the not-equal operator.
        public static bool operator !=(TransactionalResourceVersion2 operand1, TransactionalResourceVersion2 operand2)
        {
            return operand1.CompareTo(operand2) != 0;
        }

        #endregion

        #region IEquatable<T> methods

        public bool Equals(TransactionalResourceVersion2 other)
        {
            return TimeStamp == other.TimeStamp && WriteNumber == other.WriteNumber;
        }

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(null, obj)) return false;
            return obj is TransactionalResourceVersion2 && Equals((TransactionalResourceVersion2)obj);
        }

        public override int GetHashCode()
        {
            unchecked { return (TimeStamp.GetHashCode() * 397) ^ WriteNumber; }
        }

        #endregion

    }



}
