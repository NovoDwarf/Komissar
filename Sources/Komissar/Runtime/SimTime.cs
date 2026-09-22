namespace Komissar.Runtime;

public readonly record struct SimTime(long Tick, TimeSpan Delta, DateTimeOffset Timestamp);