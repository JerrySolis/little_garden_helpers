namespace LGH.Core
{
    /// <summary>
    /// Wall-clock time source, in whole UTC Unix seconds.
    /// Injected so growth can be tested without waiting for real time to pass.
    /// </summary>
    public interface IClock
    {
        long UtcNowUnix { get; }
    }
}
