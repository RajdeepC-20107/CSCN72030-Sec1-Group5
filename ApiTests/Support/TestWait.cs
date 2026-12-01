namespace ApiTests.Support;

/// <summary>
/// Polls an asynchronous condition without baking fixed sleeps into the tests.
/// </summary>
public static class TestWait
{
    public static async Task<T> UntilAsync<T>(
        Func<Task<T>> read,
        Func<T, bool> predicate,
        int timeoutMilliseconds = 5_000)
    {
        DateTime deadline = DateTime.UtcNow.AddMilliseconds(timeoutMilliseconds);
        Exception? lastFailure = null;

        while (true)
        {
            try
            {
                T value = await read();
                if (predicate(value))
                {
                    return value;
                }
            }
            catch (Exception ex)
            {
                // SQLite can briefly report a lock while the writer commits.
                lastFailure = ex;
            }

            if (DateTime.UtcNow >= deadline)
            {
                string message = $"The condition was not met within {timeoutMilliseconds} ms.";
                throw lastFailure is null
                    ? new AssertFailedException(message)
                    : new AssertFailedException(message, lastFailure);
            }

            await Task.Delay(25);
        }
    }
}
