using Komissar.Diagnostics.Interfaces;
using Komissar.Diagnostics.Metrics;
using Komissar.Enums;
using Komissar.Runtime;
using Komissar.Systems.Interfaces;

namespace Komissar.Systems;

public sealed class SimExecutor<TState>
{
    private readonly TState _state;
    
    private readonly SimClock _simClock;
    private readonly SimOptions _options;
    private readonly TimeProvider _timeProvider;

    public SimExecutor(
        TState state,
        SimClock simClock,
        SimOptions options,
        TimeProvider timeProvider)
    {
        _state = state;
        _simClock = simClock;
        _options = options;
        _timeProvider = timeProvider;
    }

    public SimExecutionResult Execute(ExecutionPlan<TState> plan, SimExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(plan);

        var metrics = new List<SystemMetrics>(plan.SystemCount);

        for (var waveIndex = 0; waveIndex < plan.Waves.Count; waveIndex++) 
            ExecuteWave(plan.Waves[waveIndex], waveIndex, context, metrics);

        return new SimExecutionResult(metrics);
    }
    
    private void ExecuteWave(ExecutionWave<TState> wave, int waveIndex, SimExecutionContext context, List<SystemMetrics> metrics)
    {
        if (wave.Systems.Count == 0)
            return;

        if (ShouldExecuteSequentially(wave))
        {
            ExecuteSequentially(wave.Systems, waveIndex, context, metrics);
            return;
        }

        ExecuteInParallel(wave, waveIndex, context, metrics);
    }
    
    private bool ShouldExecuteSequentially(
        ExecutionWave<TState> wave)
    {
        return wave.ExecutionMode == SimExecutionMode.Sequential
            || _options.MaxDegreeOfParallelism == 1
            || wave.Systems.Count == 1;
    }

    private void ExecuteSequentially(IReadOnlyList<ISimSystem<TState>> systems, int waveIndex, SimExecutionContext context, List<SystemMetrics> metrics)
    {
        foreach (var system in systems)
        {
            var execution = ExecuteSystem(system, waveIndex, context);

            execution.Commands.Apply(_state);
            metrics.Add(execution.Metrics);
        }
    }
    
    private void ExecuteInParallel(ExecutionWave<TState> wave, int waveIndex, SimExecutionContext context, List<SystemMetrics> metrics)
    {
        var executions = new SystemExecution[wave.Systems.Count];

        var parallelOptions = new ParallelOptions
        {
            MaxDegreeOfParallelism = _options.MaxDegreeOfParallelism
        };

        Parallel.For(0, wave.Systems.Count, parallelOptions, index => { executions[index] = ExecuteSystem(wave.Systems[index], waveIndex, context); });

        foreach (var execution in executions)
        {
            execution.Commands.Apply(_state);
            metrics.Add(execution.Metrics);
        }
    }
    
    private SystemExecution ExecuteSystem(
        ISimSystem<TState> system,
        int waveIndex,
        SimExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(system);

        var commands = new CommandBuffer<TState>();

        var simulationContext = CreateSimulationContext(
            context,
            commands);

        var startedAt = _timeProvider.GetTimestamp();

        system.Execute(simulationContext);

        var metrics = new SystemMetrics(
            system.GetType().Name,
            context.Tick,
            _timeProvider.GetElapsedTime(startedAt),
            waveIndex);

        return new SystemExecution(commands, metrics);
    }
    
    private SimContext<TState> CreateSimulationContext(SimExecutionContext context, CommandBuffer<TState> commands)
    {
        return new SimContext<TState>(_state, new SimTime(context.Tick, context.Delta, context.Timestamp), commands);
    }

    private SystemMetrics CreateSystemMetrics(
        ISimSystem<TState> system,
        SimExecutionContext context,
        int waveIndex,
        long startedAt)
    {
        return new SystemMetrics(
            system.GetType().Name,
            context.Tick,
            _timeProvider.GetElapsedTime(startedAt),
            waveIndex);
    }
    
    private sealed record SystemExecution(CommandBuffer<TState> Commands, SystemMetrics Metrics);
    
}

public sealed class SimExecutionResult
{
    public SimExecutionResult(IReadOnlyList<SystemMetrics> systems)
    {
        Systems = systems;
    }

    public IReadOnlyList<SystemMetrics> Systems { get; }
}

public interface ICommandWriter<TState>
{
    public void Add<TCommand>(TCommand command);
}