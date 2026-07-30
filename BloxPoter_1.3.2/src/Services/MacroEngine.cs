using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using BloxPoter.Models;

namespace BloxPoter.Services
{
    public class MacroEngine
    {
        private readonly ObservableCollection<ActionItem> _actions;
        private CancellationTokenSource? _cts;
        private int _activeCount;
        private readonly object _lock = new();

        public bool IsRunning { get; private set; }

        public event Action? AllFinished;
        public event Action<string>? StatusChanged;

        public MacroEngine(ObservableCollection<ActionItem> actions)
        {
            _actions = actions;
        }

        public void Start()
        {
            lock (_lock)
            {
                if (IsRunning) return;
                IsRunning = true;
            }

            _cts = new CancellationTokenSource();
            var token = _cts.Token;
            _activeCount = 0;

            StatusChanged?.Invoke("running");

            foreach (var action in _actions)
            {
                if (!action.Enabled)
                {
                    action.Status = "disabled";
                    continue;
                }

                action.Pressed = 0;
                action.Status = "running";
                Interlocked.Increment(ref _activeCount);
                _ = Task.Run(() => RunActionLoop(action, token), token);
            }

            if (_activeCount == 0)
            {
                IsRunning = false;
                StatusChanged?.Invoke("idle");
            }
        }

        public void Stop()
        {
            lock (_lock)
            {
                if (!IsRunning) return;
                IsRunning = false;
            }
            _cts?.Cancel();
            StatusChanged?.Invoke("stopped");
            foreach (var action in _actions)
            {
                if (action.Enabled && action.Status != "done")
                {
                    action.Status = "stopped";
                }
            }
        }

        private async Task RunActionLoop(ActionItem action, CancellationToken token)
        {
            var rng = new Random();
            int target = Math.Max(1, action.Count);

            try
            {
                while (!token.IsCancellationRequested)
                {
                    double jitterOffset = (rng.NextDouble() * 2 - 1) * action.Jitter;
                    double wait = Math.Max(0.05, action.Interval + jitterOffset);
                    await Task.Delay(TimeSpan.FromSeconds(wait), token);

                    if (token.IsCancellationRequested) break;

                    InputSimulator.Fire(action);

                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        action.Pressed++;
                        action.Status = $"{action.Pressed}/{target}";
                    });

                    if (action.Pressed >= target)
                    {
                        Application.Current.Dispatcher.Invoke(() => action.Status = "done");
                        break;
                    }
                }
            }
            catch (TaskCanceledException)
            {
            }
            finally
            {
                if (Interlocked.Decrement(ref _activeCount) <= 0)
                {
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        lock (_lock) { IsRunning = false; }
                        StatusChanged?.Invoke("finished, waiting for start");
                        AllFinished?.Invoke();
                    });
                }
            }
        }
    }
}
