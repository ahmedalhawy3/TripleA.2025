using System;
using System.Windows;
using Velopack;

namespace SimpleAccountingAppNew
{
    public static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            // Velopack must be initialized BEFORE any WPF code
            var app = VelopackApp.Build();
            app.Run();

            // Handle --pack command for packaging
            if (args.Length > 0 && args[0] == "--pack")
            {
                return;
            }

            var application = new App();
            application.InitializeComponent();
            application.Run();
        }
    }
}
