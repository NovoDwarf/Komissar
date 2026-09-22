using Komissar.Attributes;
using Komissar.Enums;
using Komissar.Systems.Interfaces;
using Komissar.Utilities;

namespace Komissar.Systems;

public sealed class SimPlanner<TState>
{
    private readonly TopoSorter _sorter;

    public SimPlanner(TopoSorter sorter)
    {
        ArgumentNullException.ThrowIfNull(sorter);

        _sorter = sorter;
    }

    public ExecutionPlan<TState> Build(IEnumerable<ISimSystem<TState>> systems)
    {
        ArgumentNullException.ThrowIfNull(systems);

        var systemList = systems.ToList();

        if (systemList.Count == 0)
            return ExecutionPlan<TState>.Empty;

        ValidateSystems(systemList);

        var graph = BuildDependencyGraph(systemList);

        ValidateGraph(graph);

        var levels = _sorter.Sort(graph);

        return BuildExecutionPlan(systemList, levels);
    }

    private static ExecutionPlan<TState> BuildExecutionPlan(IReadOnlyList<ISimSystem<TState>> systems, IReadOnlyList<IReadOnlyList<Type>> levels)
    {
        var waves = BuildExecutionWaves(systems, levels);

        return new ExecutionPlan<TState>(waves);
    }
    
    private static void ValidateSystems(IReadOnlyList<ISimSystem<TState>> systems)
    {
        var duplicates = systems
            .GroupBy(system => system.GetType())
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToList();

        if (duplicates.Count == 0)
            return;

        var names = string.Join(", ", duplicates.Select(type => type.Name));

        throw new InvalidOperationException($"Duplicate simulation systems detected: {names}.");
    }

    private static SystemDependencyGraph BuildDependencyGraph(IReadOnlyList<ISimSystem<TState>> systems)
    {
        var graph = new SystemDependencyGraph();

        var registeredTypes = systems
            .Select(system => system.GetType())
            .ToHashSet();

        foreach (var system in systems)
        {
            var systemType = system.GetType();

            graph.AddSystem(systemType);

            var attributes = systemType
                .GetCustomAttributes(
                    inherit: false);

            foreach (var attribute in attributes)
            {
                switch (attribute)
                {
                    case RunsAfterAttribute runsAfter:
                    {
                        ValidateDependency(systemType, runsAfter.SystemType, registeredTypes);
                        graph.AddDependency(systemType, runsAfter.SystemType);
                        break;
                    }

                    case RunsBeforeAttribute runsBefore:
                    {
                        ValidateDependency(systemType, runsBefore.SystemType, registeredTypes);
                        graph.AddDependency(runsBefore.SystemType, systemType);
                        break;
                    }
                }
            }
        }

        return graph;
    }

    private static void ValidateDependency(Type systemType, Type dependency, IReadOnlySet<Type> registeredTypes)
    {
        if (registeredTypes.Contains(dependency))
            return;

        throw new InvalidOperationException(
            $"System '{systemType.Name}' references " +
            $"unregistered system '{dependency.Name}'.");
    }

    private static void ValidateGraph(SystemDependencyGraph graph)
    {
        
    }

    private static IReadOnlyList<ExecutionWave<TState>> BuildExecutionWaves(
        IReadOnlyList<ISimSystem<TState>> systems,
        IReadOnlyList<IReadOnlyList<Type>> levels)
    {
        var systemsByType = systems.ToDictionary(
            system => system.GetType());

        var waves = new List<ExecutionWave<TState>>(
            levels.Count);

        for (var index = 0; index < levels.Count; index++)
        {
            var level = levels[index];

            var waveSystems = level
                .Select(type => systemsByType[type])
                .ToList()
                .AsReadOnly();

            var executionMode = DetermineExecutionMode(waveSystems);

            waves.Add(new ExecutionWave<TState>(index, waveSystems, executionMode));
        }

        return waves.AsReadOnly();
    }

    private static SimExecutionMode DetermineExecutionMode(IReadOnlyList<ISimSystem<TState>> systems)
    {
        if (systems.Count <= 1)
            return SimExecutionMode.Sequential;

        var hasSequential = systems.Any(system => system.ExecutionMode == SimExecutionMode.Sequential);

        if (hasSequential)
            return SimExecutionMode.Sequential;

        return SimExecutionMode.Parallel;
    }
}