// App.xaml.cs
using System;
using System.IO;
using System.Linq;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using SimpleAccountingAppNew.Models;
using SimpleAccountingAppNew.Services;
using SimpleAccountingAppNew.Settings;
using Microsoft.Data.Sqlite;
using System.Threading.Tasks;

namespace SimpleAccountingAppNew
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private static NotificationSchedulerService? _notificationScheduler;
        public static int UnreadNotificationCount { get; set; } = 0;
        private static string? _logFilePath;
        public static string? CurrentUsername { get; set; }

        // حالة Full Screen المشتركة بين جميع الصفحات
        public static bool IsFullScreen { get; set; } = false;
        private static UpdateService? _updateService;

        private static void InitializeLogging()
        {
            try
            {
                string logDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TripleA_UserData", "Logs");
                Directory.CreateDirectory(logDir);
                _logFilePath = Path.Combine(logDir, $"app_{DateTime.Now:yyyyMMdd_HHmmss}.log");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error initializing logging: {ex.Message}");
            }
        }





        private static async Task CheckForUpdatesAsync()
        {
            try
            {
                _updateService = new UpdateService();
                var release = await _updateService.CheckForUpdatesAsync();

                if (release != null)
                {
                    // Show update banner (will be implemented in UI)
                    LogException(new Exception($"Update available: {release.TagName}"), "UpdateCheck");
                }
            }
            catch (Exception ex)
            {
                LogException(ex, "UpdateCheck");
            }
        }

        private static void LogException(Exception ex, string context = "")
        {
            try
            {
                if (_logFilePath == null) return;

                string logMessage = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {context}\n" +
                                   $"Exception: {ex.GetType().Name}\n" +
                                   $"Message: {ex.Message}\n" +
                                   $"StackTrace: {ex.StackTrace}\n";

                if (ex.InnerException != null)
                {
                    logMessage += $"Inner Exception: {ex.InnerException.Message}\n";
                }

                File.AppendAllText(_logFilePath, logMessage + "\n" + new string('-', 80) + "\n");
            }
            catch
            {
                // If logging fails, at least write to debug
                System.Diagnostics.Debug.WriteLine($"Error logging exception: {ex.Message}");
            }
        }

        private void SetupExceptionHandlers()
        {
            // DispatcherUnhandledException - UI thread exceptions
            this.DispatcherUnhandledException += (sender, e) =>
            {
                LogException(e.Exception, "DispatcherUnhandledException");
                string errorMessage = $"حدث خطأ غير متوقع:\n\n{e.Exception.Message}\n\nتم تسجيل الخطأ في سجل الأحداث.";
                MessageBox.Show(errorMessage, "خطأ في البرنامج", MessageBoxButton.OK, MessageBoxImage.Error);
                e.Handled = true;
            };

            // AppDomain.UnhandledException - non-UI thread exceptions
            AppDomain.CurrentDomain.UnhandledException += (sender, e) =>
            {
                if (e.ExceptionObject is Exception ex)
                {
                    LogException(ex, "AppDomain.UnhandledException");
                    string errorMessage = $"حدث خطأ خطير غير متوقع:\n\n{ex.Message}\n\nتم تسجيل الخطأ في سجل الأحداث.\nالبرنامج سيتم إغلاقه.";
                    MessageBox.Show(errorMessage, "خطأ في البرنامج", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            };

            // TaskScheduler.UnobservedTaskException - task exceptions
            TaskScheduler.UnobservedTaskException += (sender, e) =>
            {
                LogException(e.Exception, "UnobservedTaskException");
                string errorMessage = $"حدث خطأ في عملية خلفية:\n\n{e.Exception.Message}\n\nتم تسجيل الخطأ في سجل الأحداث.";
                MessageBox.Show(errorMessage, "خطأ في البرنامج", MessageBoxButton.OK, MessageBoxImage.Warning);
                e.SetObserved();
            };
        }

        public static void ShutdownApplication()
        {
            try
            {
                // Close all open windows first
                foreach (Window window in Current.Windows.OfType<Window>().ToList())
                {
                    window.Close();
                }

                // Force shutdown after a short delay to ensure all windows close
                System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(() =>
                {
                    Current.Shutdown();
                }, System.Windows.Threading.DispatcherPriority.Background);
            }
            catch (Exception ex)
            {
                LogException(ex, "ShutdownApplication");
                System.Diagnostics.Debug.WriteLine($"Error during shutdown: {ex.Message}");
                // Force shutdown anyway
                Current.Shutdown();
            }
        }

        protected override async void OnStartup(StartupEventArgs e)
        {
            // Initialize logging and exception handlers first
            InitializeLogging();
            this.SetupExceptionHandlers();

            // Initialize settings and directories
            try
            {
                AppSettings settings = AppSettings.LoadSettings();
                Directory.CreateDirectory(settings.DatabasePath.Replace("database.db", ""));
                Directory.CreateDirectory(settings.ContractsPath);
                Directory.CreateDirectory(settings.BackupPath);
            }
            catch (Exception ex)
            {
                LogException(ex, "InitializeSettings");
                System.Diagnostics.Debug.WriteLine($"Error initializing settings: {ex.Message}");
            }

            base.OnStartup(e);

            // Initialize settings
            SettingsManager.LoadSettings();

            // Check for updates in background (non-blocking) - won't block app if offline
            try
            {
                _ = CheckForUpdatesAsync();
            }
            catch
            {
                // Silently ignore update check errors - app should work offline
            }

            // Check for import command line argument
            string[] args = Environment.GetCommandLineArgs();
            if (args.Length > 1 && args[1] == "--import-backup")
            {
                string backupPath = args.Length > 2 ? args[2] : 
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), 
                    "simpleaccounting_backup.db");
                DatabaseImporter.ImportFromBackup(backupPath);
                Shutdown();
                return;
            }

            // Initialize database
            try
            {
                // Use the same database path as settings
                string dbPath = AppSettings.GetDatabasePath();
                string? dbDirectory = Path.GetDirectoryName(dbPath);
                if (dbDirectory != null)
                    Directory.CreateDirectory(dbDirectory);

                // Create backup directory if it doesn't exist
                string backupDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TripleA_UserData", "Backup");
                Directory.CreateDirectory(backupDir);

                using (var dbContext = new AppDbContext())
                {
                    // Check if there are pending migrations
                    var pendingMigrations = dbContext.Database.GetPendingMigrations().ToList();
                    if (pendingMigrations.Any())
                    {
                        string currentVersion = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "unknown";
                        string backupFileName = $"backup_v{currentVersion}_to_pending_{DateTime.Now:yyyyMMdd_HHmmss}.db";
                        string backupPath = Path.Combine(backupDir, backupFileName);

                        // Create backup using SQLite backup API (not File.Copy for WAL databases)
                        try
                        {
                            using (var sourceConnection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={dbPath}"))
                            using (var backupConnection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={backupPath}"))
                            {
                                sourceConnection.Open();
                                backupConnection.Open();

                                sourceConnection.BackupDatabase(backupConnection);
                            }

                            LogException(new Exception($"Backup created: {backupFileName}"), "MigrationBackup");

                            // Keep only last 5 backups
                            var backupFiles = Directory.GetFiles(backupDir, "backup_*.db")
                                .OrderByDescending(f => File.GetCreationTime(f))
                                .Skip(5);

                            foreach (var oldBackup in backupFiles)
                            {
                                try
                                {
                                    File.Delete(oldBackup);
                                }
                                catch { }
                            }
                        }
                        catch (Exception backupEx)
                        {
                            LogException(backupEx, "MigrationBackup");
                            MessageBox.Show(
                                $"فشل إنشاء النسخة الاحتياطية قبل التحديث:\n\n{backupEx.Message}\n\nهل تريد المتابعة؟",
                                "تحذير: النسخ الاحتياطية",
                                MessageBoxButton.YesNo,
                                MessageBoxImage.Warning);

                            if (MessageBoxResult.No == MessageBox.Show(
                                "هل تريد إلغاء عملية التحديث؟",
                                "إلغاء التحديث",
                                MessageBoxButton.YesNo,
                                MessageBoxImage.Question))
                            {
                                Shutdown();
                                return;
                            }
                        }
                    }

                    // Set a reasonable timeout for the migration
                    dbContext.Database.SetCommandTimeout(TimeSpan.FromSeconds(30));

                    try
                    {
#if DEBUG
                        // TEST: Use isolated database for testing
                        string isolatedDb = Environment.GetEnvironmentVariable("TRIPLEA_ISOLATED_DB");
                        if (!string.IsNullOrEmpty(isolatedDb))
                        {
                            dbContext.Database.SetConnectionString(isolatedDb);
                        }

                        // TEST: Simulate failed migration using environment variable
                        if (Environment.GetEnvironmentVariable("TRIPLEA_FAIL_MIGRATION") == "1")
                        {
                            throw new Exception("TEST: Simulated migration failure for testing (TRIPLEA_FAIL_MIGRATION=1)");
                        }
#endif
                        dbContext.Database.Migrate();
                    }
                    catch (Exception migrationEx)
                    {
                        LogException(migrationEx, "DatabaseMigration");

                        // Find the most recent backup
                        var backupFiles = Directory.GetFiles(backupDir, "backup_*.db")
                            .OrderByDescending(f => File.GetCreationTime(f))
                            .FirstOrDefault();

                        if (backupFiles != null)
                        {
                            // استرجاع تلقائي بدون سؤال المستخدم
                            try
                            {
                                dbContext.Dispose();
                                using (var sourceConnection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={backupFiles}"))
                                using (var targetConnection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={dbPath}"))
                                {
                                    sourceConnection.Open();
                                    targetConnection.Open();
                                    sourceConnection.BackupDatabase(targetConnection);
                                }
                                MessageBox.Show($"Migration failed. Auto-restored from backup.\n\n{migrationEx.Message}\n\nBackup: {Path.GetFileName(backupFiles)}\n\nContact support.", "Migration Failed - Auto-Restored", MessageBoxButton.OK, MessageBoxImage.Error);
                                Shutdown();
                                return;
                            }
                            catch (Exception restoreEx)
                            {
                                LogException(restoreEx, "BackupRestore");
                                MessageBox.Show($"Migration failed AND restore failed.\n\nMigration: {migrationEx.Message}\nRestore: {restoreEx.Message}\n\nContact support.", "Critical Error", MessageBoxButton.OK, MessageBoxImage.Error);
                                Shutdown();
                                return;
                            }
                        }
                        else
                        {
                            MessageBox.Show(
                                $"فشل تحديث قاعدة البيانات ولا توجد نسخة احتياطية:\n\n{migrationEx.Message}\n\nيرجى التواصل مع الدعم الفني.",
                                "فشل التحديث",
                                MessageBoxButton.OK,
                                MessageBoxImage.Error);

                            Shutdown();
                            return;
                        }
                    }

                    // Enable WAL Mode for better concurrency
                    AppDbContext.EnableWalMode();

                    // Create default users if needed
                    DatabaseSeeder.SeedDefaultUsers(dbContext);

                    // Recalculate all workflows progress with weighted calculation (only once)
                    var progressService = new WorkflowProgressService(dbContext);
                    try
                    {
                        await progressService.RecalculateAllWorkflowsProgressAsyncOnceAsync();
                    }
                    catch (Exception ex)
                    {
                        LogException(ex, "RecalculateProgress");
                        System.Diagnostics.Debug.WriteLine($"Error recalculating progress: {ex.Message}");
                    }

                    // Start notification scheduler
                    try
                    {
                        _notificationScheduler = new NotificationSchedulerService();
                        _notificationScheduler.Start();
                        System.Diagnostics.Debug.WriteLine("Notification scheduler started successfully");
                    }
                    catch (Exception ex)
                    {
                        LogException(ex, "StartNotificationScheduler");
                        System.Diagnostics.Debug.WriteLine($"Error starting notification scheduler: {ex.Message}");
                    }

                    // Check for unread notifications on startup
                    try
                    {
                        var unreadCount = dbContext.Notifications.Count(n => !n.IsRead);
                        if (unreadCount > 0)
                        {
                            // Store count for later use in login page
                            App.UnreadNotificationCount = unreadCount;
                            System.Diagnostics.Debug.WriteLine($"Found {unreadCount} unread notifications on startup");
                        }
                    }
                    catch (Exception ex)
                    {
                        LogException(ex, "CheckUnreadNotifications");
                        System.Diagnostics.Debug.WriteLine($"Error checking unread notifications: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                LogException(ex, "InitializeDatabase");
                MessageBox.Show($"حدث خطأ أثناء تهيئة قاعدة البيانات: {ex.Message}\n\nتم تسجيل الخطأ في سجل الأحداث.", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            // Open login window (this prevents the app from exiting immediately)
            try
            {
                LoginPage loginWindow = new LoginPage();
                loginWindow.Show();
            }
            catch (Exception ex)
            {
                LogException(ex, "OpenLoginPage");
                MessageBox.Show($"خطأ في فتح نافذة تسجيل الدخول: {ex.Message}\n\nتم تسجيل الخطأ في سجل الأحداث.", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown(1);
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            // Stop notification scheduler
            try
            {
                _notificationScheduler?.Stop();
                System.Diagnostics.Debug.WriteLine("Notification scheduler stopped");
            }
            catch (Exception ex)
            {
                LogException(ex, "StopNotificationScheduler");
                System.Diagnostics.Debug.WriteLine($"Error stopping notification scheduler: {ex.Message}");
            }

            // Cleanup and backup on exit
            try
            {
                AppSettings settings = AppSettings.LoadSettings();
                if (settings.AutoBackup)
                {
                    // Dispose all DbContexts to release database locks
                    DbContextManager.DisposeSharedContext();

                    // Wait a bit to ensure all connections are closed
                    System.Threading.Thread.Sleep(200);

                    // Use BackupService for safer direct backup
                    var backupService = new BackupService(new AppDbContext());
                    string backupFile = Path.Combine(settings.BackupPath, $"backup_{DateTime.Now:yyyyMMdd_HHmmss}.db");

                    // Create direct backup (handles locks properly)
                    backupService.CreateDirectBackupAsync(backupFile).Wait();
                }
            }
            catch (Exception ex)
            {
                LogException(ex, "ExitBackup");
                // Log error but don't prevent exit
                Console.WriteLine($"Error during exit backup: {ex.Message}");
            }
            
            base.OnExit(e);
        }
    }
}

