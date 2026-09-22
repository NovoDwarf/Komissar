using Komissar.Enums;
using Komissar.Runtime;

namespace Komissar.Systems.Interfaces;

public interface ISimSystem<TState>
{
    public SimExecutionMode ExecutionMode { get; }

    public void Execute(SimContext<TState> context);
    
}