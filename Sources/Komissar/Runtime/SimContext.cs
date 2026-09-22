using Komissar.Systems;

namespace Komissar.Runtime;

public sealed class SimContext<TState>
{
    public SimContext(
        TState state,
        SimTime time,
        CommandBuffer<TState> commands)
    {
        State = state;
        Time = time;
        Commands = commands;
    }

    public TState State { get; }
    
    public SimTime Time { get; }
    public CommandBuffer<TState> Commands { get; }
}