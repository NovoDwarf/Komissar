using Komissar.Enums;
using Komissar.Systems.Interfaces;

namespace Komissar.Systems;

public class ExecutionWave<TState>
{
	public ExecutionWave(
		int index,
		IReadOnlyList<ISimSystem<TState>> systems,
		SimExecutionMode executionMode)
	{
		Index = index;
		Systems = systems;
		ExecutionMode = executionMode;
	}
	
	public int Index { get; }
	public IReadOnlyList<ISimSystem<TState>> Systems { get; }
	public SimExecutionMode ExecutionMode { get; }
}