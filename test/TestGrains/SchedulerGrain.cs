using System;
using System.Threading.Tasks;
using Orleans;
using UnitTests.GrainInterfaces;
using System.Collections.Generic;
using System.Linq;
using Orleans.Concurrency;
using Orleans.Runtime;
using System.Text;
using System.Diagnostics;

namespace UnitTests.Grains
{
    [Reentrant]
    public class SchedulerGrain : Grain, ISchedulerGrain
    {
        private IReadOnlyList<SchedulerStep> schedule;
        private TimeSpan timeout;
        private Dictionary<string, ParticipantInfo> participants;
        private int nextStep;
        private int free;
        private TaskCompletionSource<int> endOfSchedulePromise;

        private class ParticipantInfo
        {
            public string Name;
            public TaskCompletionSource<int> Promise;
            public string Label;
            public bool Blocked;
            public HashSet<string> Releases;
        }

        public Task Initialize(IEnumerable<SchedulerStep> schedule, TimeSpan timeout)
        {
            this.schedule = schedule.ToList();
            this.timeout = timeout;
            participants = new Dictionary<string, ParticipantInfo>();
            foreach (var p in schedule.Select(step => step.ParticipantId).Distinct())
            {
                participants.Add(p, new ParticipantInfo() {
                    Name = p,
                    Label = "(not started)",
                    Releases = new HashSet<string>()
                });
            }
            nextStep = 0;
            free = participants.Count;
            endOfSchedulePromise = new TaskCompletionSource<int>();
            return TaskDone.Done;
        }

        private string FormatState()
        {
            return string.Join(",", participants.Select(kvp => $"{kvp.Key}:{kvp.Value.Label}"));
        }

        public Task Step(string participantId, string label)
        {
            // we are no longer tracking steps once the schedule has completed 
            if (endOfSchedulePromise.Task.IsCompleted)
                return TaskDone.Done;

            // sanity check: this participant must appear in the schedule
            ParticipantInfo info;
            if (!participants.TryGetValue(participantId, out info))
            {
                throw new OrleansException($"Invalid step: unknown participant {participantId}");
            }

            // sanity check: same participant must not perform concurrent steps
            if (participants[participantId].Promise != null)
            {
                return Error($"Invalid scheduler reentrancy: participant {participantId} reached {label} while blocked at {participants[participantId].Label}. State={FormatState()}", info);
            }

            // participant must not continue while blocked
            if (participants[participantId].Blocked)
            {
                return Error($"Invalid schedule: participant {participantId} reached {label} while blocked. State={FormatState()}", info);
            }

            // check if the label matches the expected label
            var pschedule = schedule
                .Select((step, pos) => new KeyValuePair<int, SchedulerStep>(pos, step))
                .Skip(nextStep).Where(kvp => kvp.Value.ParticipantId == participantId);

            if (pschedule.FirstOrDefault().Value?.ExpectedLabel == SchedulerStep.ReleaseLabel)
                pschedule = pschedule.Skip(1);

            var expected = pschedule.FirstOrDefault();

            var expectedlabel = expected.Value?.ExpectedLabel ?? SchedulerStep.CompletionLabel;

            if (expectedlabel != label)
            {
                var msg = $"Participant {participantId} deviated from expected schedule: reached label {label}, not {expected.Value.ExpectedLabel}. State={FormatState()}";
                info.Label = info.Label + $"(expected:{expected.Value.ExpectedLabel})";
                return Error(msg, info);
            }

            info.Label = label; 

            if (expected.Value != null)
            {
                // check whether this participant is supposed to block next
                var nextafter = pschedule.Skip(1).FirstOrDefault().Value?.ExpectedLabel;
                if (nextafter != null && nextafter == SchedulerStep.ReleaseLabel)
                {
                    info.Blocked = true;
                }

                // check whether this participant step releases other participants
                var pos = expected.Key + 1;
                while (pos < schedule.Count && schedule[pos].ExpectedLabel == SchedulerStep.ReleaseLabel)
                {
                    var releasestep = schedule[pos++];

                    ParticipantInfo other;
                    if (!participants.TryGetValue(releasestep.ParticipantId, out other))
                    {
                        throw new OrleansException($"Invalid release step: unknown participant {releasestep.ParticipantId}");
                    }
                    info.Releases.Add(releasestep.ParticipantId);
                }
            }


            free--;

            // wait for all free threads to be captured
            if (free > 0)
            {
                return WaitForMyTurn(info);
            }


            // pop the next to go from the schedule, skipping over Release steps
            SchedulerStep nextlabel;

            do
            {
                // if we have reached the end of the schedule, signal and release
                if (nextStep >= schedule.Count)
                {
                    SignalCompletionAsynchronously(endOfSchedulePromise);
                    return WaitForMyTurn(info);
                }

                nextlabel = schedule[nextStep++];

            } while (nextlabel.ExpectedLabel == SchedulerStep.ReleaseLabel);

            var nextToGo = participants[nextlabel.ParticipantId];

            if (info != nextToGo)
            {
                WakeUp(nextToGo);
                return WaitForMyTurn(info);
            }
            else
            {
                Continue(info);
                return TaskDone.Done;
            }
        }

        private Task Error(string message, ParticipantInfo info)
        {
            var exception = new OrleansException(message);

            SignalErrorAsynchronously(endOfSchedulePromise, exception);

            return WaitForMyTurn(info);
        }

        public async Task Finish()
        {
            var timeouttask = Task.Delay(Debugger.IsAttached ? TimeSpan.FromDays(1) : timeout);

            await Task.WhenAny(endOfSchedulePromise.Task, timeouttask);

            if (!timeouttask.IsCompleted)
                await endOfSchedulePromise.Task;

            // check if all participants are at completion label 
            var incomplete = participants
                .Where(kvp => kvp.Value.Label != SchedulerStep.CompletionLabel)
                .Select(kvp => $"{kvp.Key}:{kvp.Value.Label}")
                .ToList();

            if (incomplete.Count != 0)
            {
                throw new OrleansException($"final state: {string.Join(", ", incomplete)}");
            }

            foreach (var info in participants.Values)
            {
                WakeUp(info);
            }
        }

        private async Task WaitForMyTurn(ParticipantInfo info)
        {
            // create a promise used to wake us up
            var promise = new TaskCompletionSource<int>();
            info.Promise = promise;

            // wait until we are woken up
            await promise.Task;

            Continue(info);
        }

        private void WakeUp(ParticipantInfo info)
        {
            info.Label = info.Label + "(awoken)";
            SignalCompletionAsynchronously(info.Promise);
        }

        private void Continue(ParticipantInfo info)
        {
            if (!info.Blocked)
            {
                info.Promise = null;
                info.Label = info.Label +  "(running)";

                foreach (var p in info.Releases)
                {
                    info.Label = info.Label + $"(released-{p})";
                    participants[p].Blocked = false;
                    participants[p].Label = participants[p].Label + "(released)";
                }

                free = free + 1 + info.Releases.Count;
                info.Releases.Clear();
            }
            else
            {
                info.Promise = null;
                info.Label = info.Label + "(blocked)";

                // the following provides a fake thread after the block delay
                BlockingWrapper(info).Ignore();

            }
        }
 

        private async Task BlockingWrapper(ParticipantInfo info)
        {
            var delay = Debugger.IsAttached ? TimeSpan.FromSeconds(10) : TimeSpan.FromMilliseconds(500);
            await Task.Delay(delay);

            // must wake up one
            WakeUp(participants[schedule[nextStep++].ParticipantId]);
        }


        private static void SignalCompletionAsynchronously(TaskCompletionSource<int> tcs)
        {
            // may possibly be improved under .NET 4.6
            Task.Factory.StartNew(() => tcs.TrySetResult(0));
        }

        private static void SignalErrorAsynchronously(TaskCompletionSource<int> tcs, Exception e)
        {
            // may possibly be improved under .NET 4.6
            Task.Factory.StartNew(() => tcs.TrySetException(e));
        }


    }
}
