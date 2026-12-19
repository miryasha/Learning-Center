using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace TimeLog.Tests;

/// <summary>
/// Holds one database query until the test lets it go. While it waits, the test can do what a user does while the app
/// waits for the database (pick a project, click again), at exactly that moment, every run. A race that shows up once
/// in fifty runs on a busy PC becomes an ordinary test that fails every time the bug is there.
/// </summary>
public sealed class QueryGate : DbCommandInterceptor
{
    private readonly Lock _lock = new();
    private TaskCompletionSource _open = new();
    private TaskCompletionSource _reached = new();
    private int _countdown;   // 0: nothing is held

    /// <summary>Completes when the held query has arrived and is waiting.</summary>
    public Task Reached => _reached.Task;

    /// <summary>The <paramref name="number"/>th query from now (1 = the next one) waits until <see cref="Release"/>.</summary>
    public void HoldQuery(int number = 1)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(number, 1);
        lock (_lock)
        {
            _open = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _reached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _countdown = number;
        }
    }

    /// <summary>Lets the held query run.</summary>
    public void Release() => _open.TrySetResult();

    public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        Task? wait = null;
        lock (_lock)
        {
            if (_countdown > 0 && --_countdown == 0)
            {
                _reached.TrySetResult();
                wait = _open.Task;
            }
        }

        if (wait is not null)
            await wait.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);

        return result;
    }
}
