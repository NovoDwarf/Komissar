namespace Komissar.Systems;

public readonly struct SimExecutionContext
{
	public SimExecutionContext(long tick, TimeSpan delta, DateTimeOffset timestamp, long startedAt)
	{
		Tick = tick;
		Delta = delta;
		Timestamp = timestamp;
		StartedAt = startedAt;
	}

	public long Tick { get; }

	public TimeSpan Delta { get; }

	public DateTimeOffset Timestamp { get; }

	internal long StartedAt { get; }
}