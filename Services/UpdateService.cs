using System;
using System.IO;
using System.Threading.Tasks;
using Velopack;
using Velopack.Sources;

namespace SimpleAccountingAppNew.Services
{
    public class UpdateService
    {
        private static readonly string LogPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "TripleA", "update-log.txt");

        private readonly UpdateSettings _settings;

        public UpdateService()
        {
            _settings = UpdateSettings.Load();
        }

        public bool IsUpdateCheckDisabled()
        {
            // Skip update check if running from Visual Studio (not installed)
            try
            {
                var appId = Environment.GetEnvironmentVariable("VELOPACK_APP_ID");
                return string.IsNullOrEmpty(appId);
            }
            catch
            {
                return true;
            }
        }

        public IUpdateSource CreateUpdateSource()
        {
            if (_settings.UpdateSource == "github" && !string.IsNullOrEmpty(_settings.GitHubOwner) && !string.IsNullOrEmpty(_settings.GitHubRepo))
            {
                bool allowPrerelease = _settings.Channel == "beta";
                return new GithubSource(_settings.GitHubOwner, _settings.GitHubRepo, allowPrerelease);
            }
            else if (_settings.UpdateSource == "web" && !string.IsNullOrEmpty(_settings.UpdateUrl))
            {
                return new SimpleWebSource(_settings.UpdateUrl);
            }
            else
            {
                // Default to empty source (no updates)
                return new SimpleWebSource("");
            }
        }

        public async Task<UpdateInfo?> CheckForUpdatesAsync(TimeSpan timeout)
        {
            if (IsUpdateCheckDisabled())
            {
                Log("Update check disabled (running from Visual Studio)");
                return null;
            }

            try
            {
                var source = CreateUpdateSource();
                // Skip SimpleWebSource check if it's empty - let it fail naturally
                if (source is SimpleWebSource sws && string.IsNullOrEmpty(_settings.UpdateUrl))
                {
                    Log("Update source not configured");
                    return null;
                }

                using var cts = new System.Threading.CancellationTokenSource(timeout);
                var updateManager = new UpdateManager(source);
                var updateInfo = await updateManager.CheckForUpdatesAsync();

                if (updateInfo != null)
                {
                    Log($"Update available: {updateInfo.TargetFullRelease.Version}");
                }
                else
                {
                    Log("No updates available");
                }

                return updateInfo;
            }
            catch (System.OperationCanceledException)
            {
                Log("Update check timed out");
                return null;
            }
            catch (Exception ex)
            {
                Log($"Update check failed: {ex.Message}");
                return null;
            }
        }

        public async Task<bool> DownloadUpdateAsync(UpdateInfo updateInfo, Action<int> progressCallback)
        {
            try
            {
                var source = CreateUpdateSource();
                var updateManager = new UpdateManager(source);

                await updateManager.DownloadUpdatesAsync(updateInfo, progressCallback);
                Log("Update downloaded successfully");
                return true;
            }
            catch (Exception ex)
            {
                Log($"Update download failed: {ex.Message}");
                return false;
            }
        }

        public void RestartAndApplyUpdate()
        {
            Log("Restarting to apply update");
            var updateManager = new UpdateManager(CreateUpdateSource());
            updateManager.ApplyUpdatesAndRestart(null, null);
        }

        public bool IsUpdateRequired(UpdateInfo updateInfo)
        {
            if (string.IsNullOrEmpty(_settings.MinimumVersion))
                return false;

            try
            {
                var currentVersion = new Version(System.Reflection.Assembly.GetExecutingAssembly().GetName().Version!.ToString());
                var minimumVersion = new Version(_settings.MinimumVersion);
                var newVersion = new Version(updateInfo.TargetFullRelease.Version.ToString());

                return newVersion >= minimumVersion && currentVersion < minimumVersion;
            }
            catch
            {
                return false;
            }
        }

        private static void Log(string message)
        {
            try
            {
                var directory = Path.GetDirectoryName(LogPath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var logMessage = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}";
                File.AppendAllText(LogPath, logMessage + Environment.NewLine);
            }
            catch { }
        }
    }
}
