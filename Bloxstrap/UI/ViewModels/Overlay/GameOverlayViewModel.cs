using System.Windows;

namespace Bloxstrap.UI.ViewModels.Overlay
{
    public class GameOverlayViewModel : NotifyPropertyChangedViewModel
    {
        private string _gameName = "Not in game";
        private string _serverLocation = "Unknown";
        private string _sessionTime = "0:00:00";
        private string _playerCount = "0";
        private DateTime? _gameJoinTime;

        public string GameName
        {
            get => _gameName;
            set
            {
                _gameName = value;
                OnPropertyChanged(nameof(GameName));
            }
        }

        public string ServerLocation
        {
            get => _serverLocation;
            set
            {
                _serverLocation = value;
                OnPropertyChanged(nameof(ServerLocation));
            }
        }

        public string SessionTime
        {
            get => _sessionTime;
            set
            {
                _sessionTime = value;
                OnPropertyChanged(nameof(SessionTime));
            }
        }

        public string PlayerCount
        {
            get => _playerCount;
            set
            {
                _playerCount = value;
                OnPropertyChanged(nameof(PlayerCount));
            }
        }

        public void UpdateFromActivityData(ActivityData? data)
        {
            if (data == null)
            {
                GameName = "Not in game";
                ServerLocation = "Unknown";
                PlayerCount = "0";
                _gameJoinTime = null;
                SessionTime = "0:00:00";
                return;
            }

            // Update game name from universe details
            if (data.UniverseDetails?.Data?.Name != null)
            {
                GameName = data.UniverseDetails.Data.Name;
            }
            else
            {
                GameName = $"Place {data.PlaceId}";
            }

            // Update server location
            _ = UpdateServerLocationAsync(data);

            // Update player count
            UpdatePlayerCount(data);

            // Set join time for session timer
            _gameJoinTime = data.TimeJoined;
            UpdateSessionTime();
        }

        private async Task UpdateServerLocationAsync(ActivityData data)
        {
            try
            {
                if (data.MachineAddressValid)
                {
                    var location = await data.QueryServerLocation();
                    
                    // Marshal property updates back to UI thread
                    await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
                    {
                        if (location != null)
                        {
                            // Format: "City, Region, Country"
                            ServerLocation = $"{location.City}, {location.Region}";
                            
                            // Add country flag emoji if available
                            if (!string.IsNullOrEmpty(location.Country))
                            {
                                ServerLocation = $"{GetCountryFlag(location.Country)} {ServerLocation}";
                            }
                        }
                        else
                        {
                            ServerLocation = data.MachineAddress;
                        }
                    });
                }
                else
                {
                    // Initial update on current thread (should be UI thread)
                    ServerLocation = "Local server";
                }
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine("GameOverlayViewModel::UpdateServerLocationAsync", $"Failed to get server location: {ex.Message}");
                
                // Marshal error fallback to UI thread
                await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    ServerLocation = data.MachineAddress ?? "Unknown";
                });
            }
        }

        private void UpdatePlayerCount(ActivityData data)
        {
            // Try to get player count from universe details
            if (data.UniverseDetails?.Data?.Playing != null)
            {
                PlayerCount = data.UniverseDetails.Data.Playing.ToString();
            }
            else
            {
                PlayerCount = "?";
            }
        }

        public void UpdateSessionTime()
        {
            if (_gameJoinTime.HasValue)
            {
                var duration = DateTime.Now - _gameJoinTime.Value;
                SessionTime = $"{(int)duration.TotalHours}:{duration.Minutes:D2}:{duration.Seconds:D2}";
            }
            else
            {
                SessionTime = "0:00:00";
            }
        }

        private string GetCountryFlag(string countryCode)
        {
            // Convert country code to flag emoji
            // This works by converting ISO country codes to regional indicator symbols
            if (string.IsNullOrEmpty(countryCode) || countryCode.Length != 2)
                return "";

            countryCode = countryCode.ToUpper();
            
            // Regional Indicator Symbol Letter A starts at 0x1F1E6
            char firstChar = (char)(0x1F1E6 + (countryCode[0] - 'A'));
            char secondChar = (char)(0x1F1E6 + (countryCode[1] - 'A'));
            
            return new string(new[] { firstChar, secondChar });
        }
    }
}
