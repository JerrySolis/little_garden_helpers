using System;
using LGH.Core;

namespace LGH.Runtime
{
    /// <summary>The real wall clock. Tests substitute a fake one instead.</summary>
    public class SystemClock : IClock
    {
        public long UtcNowUnix => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }
}
