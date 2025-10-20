using System.Windows.Input;
using Bloxstrap.AppData;
using Bloxstrap.Integrations;
using Bloxstrap.Models;
using Bloxstrap.UI.Elements.Overlay;

namespace Bloxstrap
{
    public class Watcher : IDisposable
    {
        private readonly InterProcessLock _lock = new("Watcher");

        private readonly WatcherData? _watcherData;
        
        private readonly NotifyIconWrapper? _notifyIcon;

        public readonly ActivityWatcher? ActivityWatcher;

        public readonly DiscordRichPresence? RichPresence;
        
        private readonly GlobalKeyboardHook? _keyboardHook;
        
        private GameOverlay? _gameOverlay;
        
        private bool _overlayVisible = false;

        public Watcher()
        {
            const string LOG_IDENT = "Watcher";

            if (!_lock.IsAcquired)
            {
                App.Logger.WriteLine(LOG_IDENT, "Watcher instance already exists");
                return;
            }

            string? watcherDataArg = App.LaunchSettings.WatcherFlag.Data;

            if (String.IsNullOrEmpty(watcherDataArg))
            {
#if DEBUG
                string path = new RobloxPlayerData().ExecutablePath;
                using var gameClientProcess = Process.Start(path);

                _watcherData = new() { ProcessId = gameClientProcess.Id };
#else
                throw new Exception("Watcher data not specified");
#endif
            }
            else
            {
                _watcherData = JsonSerializer.Deserialize<WatcherData>(Encoding.UTF8.GetString(Convert.FromBase64String(watcherDataArg)));
            }

            if (_watcherData is null)
                throw new Exception("Watcher data is invalid");

            if (App.Settings.Prop.EnableActivityTracking)
            {
                ActivityWatcher = new(_watcherData.LogFile);

                if (App.Settings.Prop.UseDisableAppPatch)
                {
                    ActivityWatcher.OnAppClose += delegate
                    {
                        App.Logger.WriteLine(LOG_IDENT, "Received desktop app exit, closing Roblox");
                        using var process = Process.GetProcessById(_watcherData.ProcessId);
                        process.CloseMainWindow();
                    };
                }

                if (App.Settings.Prop.UseDiscordRichPresence)
                    RichPresence = new(ActivityWatcher);
                
                // Subscribe to activity events to update overlay
                ActivityWatcher.OnGameJoin += OnGameJoin;
                ActivityWatcher.OnGameLeave += OnGameLeave;
            }

            _notifyIcon = new(this);
            
            // Initialize F7 keyboard hook
            try
            {
                _keyboardHook = new GlobalKeyboardHook();
                _keyboardHook.KeyPressed += OnKeyPressed;
                _keyboardHook.Start();
                App.Logger.WriteLine(LOG_IDENT, "F7 overlay keyboard hook initialized");
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine(LOG_IDENT, "Failed to initialize keyboard hook");
                App.Logger.WriteException(LOG_IDENT, ex);
            }
        }

        public void KillRobloxProcess() => CloseProcess(_watcherData!.ProcessId, true);

        public void CloseProcess(int pid, bool force = false)
        {
            const string LOG_IDENT = "Watcher::CloseProcess";

            try
            {
                using var process = Process.GetProcessById(pid);

                App.Logger.WriteLine(LOG_IDENT, $"Killing process '{process.ProcessName}' (pid={pid}, force={force})");

                if (process.HasExited)
                {
                    App.Logger.WriteLine(LOG_IDENT, $"PID {pid} has already exited");
                    return;
                }

                if (force)
                    process.Kill();
                else
                    process.CloseMainWindow();
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine(LOG_IDENT, $"PID {pid} could not be closed");
                App.Logger.WriteException(LOG_IDENT, ex);
            }
        }

        private void OnKeyPressed(object? sender, Key key)
        {
            // Only respond to F7 key
            if (key != Key.F7)
                return;

            const string LOG_IDENT = "Watcher::OnKeyPressed";

            try
            {
                // Only allow overlay when in game
                if (ActivityWatcher == null || !ActivityWatcher.InGame)
                {
                    App.Logger.WriteLine(LOG_IDENT, "F7 pressed but not in game, ignoring");
                    return;
                }

                // Marshal to UI thread - keyboard hook callback runs on non-UI thread
                System.Windows.Application.Current.Dispatcher.BeginInvoke(() =>
                {
                    try
                    {
                        // Toggle overlay visibility
                        if (_overlayVisible)
                        {
                            HideOverlay();
                        }
                        else
                        {
                            ShowOverlay();
                        }
                    }
                    catch (Exception ex)
                    {
                        App.Logger.WriteLine(LOG_IDENT, "Failed to toggle overlay on UI thread");
                        App.Logger.WriteException(LOG_IDENT, ex);
                    }
                });
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine(LOG_IDENT, "Failed to dispatch overlay toggle");
                App.Logger.WriteException(LOG_IDENT, ex);
            }
        }

        private void OnGameJoin(object? sender, EventArgs e)
        {
            const string LOG_IDENT = "Watcher::OnGameJoin";
            App.Logger.WriteLine(LOG_IDENT, "Game joined, overlay ready (press F7 to display)");
            // No UI operations needed here, just logging
        }

        private void OnGameLeave(object? sender, EventArgs e)
        {
            const string LOG_IDENT = "Watcher::OnGameLeave";
            App.Logger.WriteLine(LOG_IDENT, "Game left, hiding overlay");
            
            // ActivityWatcher events run on file-watcher thread, marshal to UI thread
            if (_overlayVisible)
            {
                System.Windows.Application.Current.Dispatcher.BeginInvoke(() =>
                {
                    try
                    {
                        HideOverlay();
                    }
                    catch (Exception ex)
                    {
                        App.Logger.WriteLine(LOG_IDENT, "Failed to hide overlay on UI thread");
                        App.Logger.WriteException(LOG_IDENT, ex);
                    }
                });
            }
        }

        private void ShowOverlay()
        {
            const string LOG_IDENT = "Watcher::ShowOverlay";

            try
            {
                // Create overlay if it doesn't exist
                if (_gameOverlay == null)
                {
                    App.Logger.WriteLine(LOG_IDENT, "Creating overlay window");
                    _gameOverlay = new GameOverlay();
                }

                // Update with current activity data
                _gameOverlay.UpdateActivityData(ActivityWatcher);
                
                // Show the overlay
                _gameOverlay.Show();
                _overlayVisible = true;
                
                App.Logger.WriteLine(LOG_IDENT, "Overlay shown");
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine(LOG_IDENT, "Failed to show overlay");
                App.Logger.WriteException(LOG_IDENT, ex);
            }
        }

        private void HideOverlay()
        {
            const string LOG_IDENT = "Watcher::HideOverlay";

            try
            {
                if (_gameOverlay != null)
                {
                    _gameOverlay.Hide();
                    _overlayVisible = false;
                    App.Logger.WriteLine(LOG_IDENT, "Overlay hidden");
                }
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine(LOG_IDENT, "Failed to hide overlay");
                App.Logger.WriteException(LOG_IDENT, ex);
            }
        }

        public async Task Run()
        {
            if (!_lock.IsAcquired || _watcherData is null)
                return;

            ActivityWatcher?.Start();

            while (Utilities.GetProcessesSafe().Any(x => x.Id == _watcherData.ProcessId))
                await Task.Delay(1000);

            if (_watcherData.AutoclosePids is not null)
            {
                foreach (int pid in _watcherData.AutoclosePids)
                    CloseProcess(pid);
            }

            if (App.LaunchSettings.TestModeFlag.Active)
                Process.Start(Paths.Process, "-settings -testmode");
        }

        public void Dispose()
        {
            App.Logger.WriteLine("Watcher::Dispose", "Disposing Watcher");

            _notifyIcon?.Dispose();
            RichPresence?.Dispose();
            
            // Clean up keyboard hook (can be done on any thread)
            if (_keyboardHook != null)
            {
                _keyboardHook.Stop();
                _keyboardHook.Dispose();
                App.Logger.WriteLine("Watcher::Dispose", "Keyboard hook disposed");
            }
            
            // Clean up overlay window - must be on UI thread
            if (_gameOverlay != null)
            {
                try
                {
                    // Check if we're already on the UI thread
                    if (System.Windows.Application.Current.Dispatcher.CheckAccess())
                    {
                        _gameOverlay.Close();
                        _gameOverlay = null;
                    }
                    else
                    {
                        // Marshal to UI thread and wait for completion
                        System.Windows.Application.Current.Dispatcher.Invoke(() =>
                        {
                            _gameOverlay.Close();
                            _gameOverlay = null;
                        });
                    }
                    App.Logger.WriteLine("Watcher::Dispose", "Game overlay disposed");
                }
                catch (Exception ex)
                {
                    App.Logger.WriteLine("Watcher::Dispose", "Failed to dispose game overlay");
                    App.Logger.WriteException("Watcher::Dispose", ex);
                }
            }

            GC.SuppressFinalize(this);
        }
    }
}
