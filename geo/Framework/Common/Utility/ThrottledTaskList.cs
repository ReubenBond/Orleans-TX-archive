using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace GeoBenchmarks.Common
{
    /// <summary>
    /// A task list that limits the total number of non-completed tasks in the list.
    /// This is similar to the <see cref="Orleans.Runtime.AsyncPipeline"/>, but all operations are asynchronous, and all tasks are kept in the list.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public class ThrottledTaskList<T> : List<T> where T : Task
    {

        private SemaphoreSlim semaphore;

        /// <summary>
        /// Create a new ThrottledTaskList.
        /// </summary>
        /// <param name="maxIncompleteTasksInList">The maximum number of incomplete tasks that can be in the list at any time.</param>
        public ThrottledTaskList(int maxIncompleteTasksInList = 10)
        {
            semaphore = new SemaphoreSlim(maxIncompleteTasksInList);
        }

        /// <summary>
        /// Add a task to the list. If number of incomplete tasks is at the limit, this waits first. 
        /// </summary>
        /// <param name="task">The task to add</param>
        /// <returns></returns>
        public async Task AddAsync(T task)
        {
            await semaphore.WaitAsync();
            Add(task);
            task.ContinueWith((t) => semaphore.Release()).Ignore();
        }

        /// <summary>
        /// Execute a function that creates a task and add it to the list. If number of incomplete tasks is at the limit, this waits first. 
        /// </summary>
        /// <param name="taskfactory">A function that returns the task to run</param>
        /// <returns></returns>
        public async Task AddAsync(Func<T> taskfactory)
        {
            await semaphore.WaitAsync();
            var task = taskfactory();
            Add(task);
            task.ContinueWith((t) => semaphore.Release()).Ignore();
        }
    }

}
