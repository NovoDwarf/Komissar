using Komissar.Diagnostics.Interfaces;
using Komissar.Runtime;
using Komissar.Systems;
using Komissar.Systems.Interfaces;
using Komissar.Utilities;

namespace Komissar;

public sealed class SimSync<TState> : SimBase<TState>
{
    public SimSync(
        TState state,
        SimOptions options,
        SimPlanner<TState> planner,
        IEnumerable<ISimSystem<TState>> systems,
        TimeProvider? timeProvider = null,
        SimClock? clock = null,
        TimeScale? timeScale = null,
        IEnumerable<ISimObserver<TState>>? observers = null)
        : base(
            state,
            options,
            planner,
            systems,
            timeProvider,
            clock,
            timeScale,
            observers)
    {
    }

    public override void Start()
    {
        ThrowIfDisposed();
        StartCore();
    }

    public override void Pause()
    {
        ThrowIfDisposed();
        PauseCore();
    }

    public override void Stop()
    {
        ThrowIfDisposed();
        StopCore();
    }

    public override void Step()
    {
        Step(Options.TickInterval);
    }

    public override void Step(TimeSpan delta)
    {
        ThrowIfDisposed();

        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(
            delta,
            TimeSpan.Zero);

        EnsureCanExecuteStep();
        ExecuteStep(delta);
    }

    public override void Update(TimeSpan realDelta)
    {
        ThrowIfDisposed();

        if (!IsRunning())
            return;

        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(realDelta, TimeSpan.Zero);

        var delta = TimeScale.Convert(realDelta);

        if (delta <= TimeSpan.Zero)
            return;

        ExecuteStep(delta);
    }

    public override void Dispose()
    {
        if (!TryMarkDisposed())
            return;

        StopCore();
    }
}