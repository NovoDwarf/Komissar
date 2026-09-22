using Komissar.Attributes;
using Komissar.Diagnostics.Interfaces;
using Komissar.Diagnostics.Metrics;
using Komissar.Enums;
using Komissar.Extensions;
using Komissar.Runtime;
using Komissar.Runtime.Interfaces;
using Komissar.Systems.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace Komissar.Consoles;

public sealed class WorldState
{
	public int Population { get; set; } = 100;

	public double Food { get; set; } = 1000;

	public double Money { get; set; } = 5000;

	public double Production { get; set; }

	public double Consumption { get; set; }
}

[RunsAfter(typeof(ProductionSystem))]
[RunsBefore(typeof(PopulationSystem))]
public sealed class MarketSystem : ISimSystem<WorldState>
{
	public SimExecutionMode ExecutionMode =>
		SimExecutionMode.Sequential;

	public void Execute(SimContext<WorldState> context)
	{
		var state = context.State;

		var foodPrice = state.Food > 1000
			? 0.95
			: 1.10;

		state.Money -= state.Consumption * foodPrice;
	}
}

[RunsBefore(typeof(ConsumptionSystem))]
public sealed class ProductionSystem : ISimSystem<WorldState>
{
	public SimExecutionMode ExecutionMode =>
		SimExecutionMode.Sequential;

	public void Execute(SimContext<WorldState> context)
	{
		var state = context.State;
		var hours = context.Time.Delta.TotalHours;

		var production = state.Population * 0.8 * hours;

		state.Production = production;
		state.Food += production;
	}
}

[RunsAfter(typeof(ProductionSystem))]
[RunsBefore(typeof(PopulationSystem))]
public sealed class ConsumptionSystem : ISimSystem<WorldState>
{
	public SimExecutionMode ExecutionMode =>
		SimExecutionMode.Sequential;

	public void Execute(SimContext<WorldState> context)
	{
		var state = context.State;
		var hours = context.Time.Delta.TotalHours;

		var consumption = state.Population * 0.5 * hours;

		state.Consumption = consumption;
		state.Food = Math.Max(0, state.Food - consumption);
	}
}

[RunsAfter(typeof(ConsumptionSystem))]
public sealed class PopulationSystem : ISimSystem<WorldState>
{
	public SimExecutionMode ExecutionMode =>
		SimExecutionMode.Sequential;

	public void Execute(SimContext<WorldState> context)
	{
		var state = context.State;

		if (state.Food > state.Population * 5)
		{
			state.Population++;
		}
	}
}

public sealed class ConsoleObserver(WorldState state) : ISimObserver<WorldState>
{
	public void OnSystemCompleted(SystemMetrics metrics)
	{
		return;
	}

	public void OnTickCompleted(TickMetrics metrics)
	{
		Console.WriteLine(
			$"Tick {metrics.Tick,3} | " +
			$"Δt {metrics.Delta.TotalSeconds,8:0.000}s | " +
			$"Population {state.Population,4} | " +
			$"Food {state.Food,10:0.00} | " +
			$"Production {state.Production,8:0.00} | " +
			$"Consumption {state.Consumption,8:0.00} | " +
			$"Systems {metrics.SystemCount} | " +
			$"Waves {metrics.WaveCount}");
	}
}

internal static class Program
{
	public static void Main(string[] args)
	{
		var services = new ServiceCollection();

	services.AddKomissar<WorldState>(options =>
	{
	    options.Mode = SimMode.Turn;
	    options.TickInterval = TimeSpan.FromMinutes(1);
	    options.MaxDegreeOfParallelism = 1;
	});

	services.AddSingleton<WorldState>();

	services.AddSingleton<ProductionSystem>();
	services.AddSingleton<ConsumptionSystem>();
	services.AddSingleton<PopulationSystem>();

	services.AddSingleton<ISimSystem<WorldState>, ProductionSystem>();
	services.AddSingleton<ISimSystem<WorldState>, ConsumptionSystem>();
	services.AddSingleton<ISimSystem<WorldState>, PopulationSystem>();
	services.AddSingleton<ISimSystem<WorldState>, MarketSystem>();

	services.AddSingleton<ConsoleObserver>();
	services.AddSingleton<ISimObserver<WorldState>>(sp =>
	    sp.GetRequiredService<ConsoleObserver>());

	using var provider = services.BuildServiceProvider();

	var simulation = provider.GetRequiredService<ISim<WorldState>>();
	var state = provider.GetRequiredService<WorldState>();

	Console.WriteLine("======================================");
	Console.WriteLine("       Komissar Console Demo");
	Console.WriteLine("======================================");
	Console.WriteLine();

	Console.WriteLine($"Status : {simulation.Status}");
	Console.WriteLine($"Tick   : {simulation.Tick}");
	Console.WriteLine();

	Console.WriteLine("=== START ===");

	simulation.Start();

	Console.WriteLine($"Status : {simulation.Status}");
	Console.WriteLine();

	Console.WriteLine("=== STEP ===");

	for (var i = 0; i < 10; i++)
	{
	    simulation.Step();
	}

	Console.WriteLine();
	Console.WriteLine("=== PAUSE ===");

	simulation.Pause();

	Console.WriteLine($"Status : {simulation.Status}");

	var pausedTick = simulation.Tick;

	simulation.Update(TimeSpan.FromSeconds(1));

	Console.WriteLine($"Tick before update : {pausedTick}");
	Console.WriteLine($"Tick after update  : {simulation.Tick}");

	Console.WriteLine();
	Console.WriteLine("=== RESUME ===");

	simulation.Start();

	for (var i = 0; i < 5; i++)
	{
	    simulation.Update(TimeSpan.FromSeconds(1));
	}

	Console.WriteLine();
	Console.WriteLine("=== LARGE STEP ===");

	simulation.Step(TimeSpan.FromHours(4));

	Console.WriteLine();
	Console.WriteLine("=== FINAL STATE ===");

	Console.WriteLine($"Status      : {simulation.Status}");
	Console.WriteLine($"Tick        : {simulation.Tick}");
	Console.WriteLine($"Population  : {state.Population}");
	Console.WriteLine($"Food        : {state.Food:0.00}");
	Console.WriteLine($"Production  : {state.Production:0.00}");
	Console.WriteLine($"Consumption : {state.Consumption:0.00}");

	simulation.Stop();

	Console.WriteLine();
	Console.WriteLine($"Stopped: {simulation.Status}");
	}
}