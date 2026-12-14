namespace AddisEats.Api.Services;

public sealed class ConcurrentRequestCounter
{
    private int _count;

    public int Increment() => Interlocked.Increment(ref _count);

    public int Current => Volatile.Read(ref _count);

    public int Reset() => Interlocked.Exchange(ref _count, 0);
}
