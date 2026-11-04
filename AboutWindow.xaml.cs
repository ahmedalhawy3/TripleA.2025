using System;
using System.IO;
using System.Text.Json;
using System.Windows;

namespace SimpleAccountingAppNew
{
    public partial class AboutWindow : Window
    {
        public AboutWindow()
        {
            InitializeComponent();
            DataContext = this;
            Version = GetVersionFromFile();
        }

        public string Version { get; set; }

        private string GetVersionFromFile()
        {
            try
            {
                // Try to read from version.json in the app directory
                var appDir = AppDomain.CurrentDomain.BaseDirectory;
                var versionFile = Path.Combine(appDir, "version.json");

                if (File.Exists(versionFile))
                {
                    var json = File.ReadAllText(versionFile);
                    var versionData = JsonSerializer.Deserialize<VersionData>(json);
                    return versionData?.Version ?? "1.0.2";
                }
            }
            catch { }

            // Fallback to assembly version
            return System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private class VersionData
        {
            public string Version { get; set; }
            public string ReleaseDate { get; set; }
            public string ProductName { get; set; }
            public string Description { get; set; }
        }
    }
}
