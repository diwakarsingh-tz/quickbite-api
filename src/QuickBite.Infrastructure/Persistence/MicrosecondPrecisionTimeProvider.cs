namespace QuickBite.Infrastructure.Persistence;

/// <summary>
/// System clock truncated to whole microseconds, the precision of PostgreSQL timestamptz. Without this, a
/// time returned by a write (e.g. placedAt in a 201) could differ in the 7th decimal from the same time read back.
/// </summary>
internal sealed class MicrosecondPrecisionTimeProvider : TimeProvider
{
    public override DateTimeOffset GetUtcNow()
    {
        var now = TimeProvider.System.GetUtcNow();
        return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));
    }
}
