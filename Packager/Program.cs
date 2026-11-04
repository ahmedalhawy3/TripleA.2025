using System;
using System.IO;
using System.Diagnostics;

namespace Packager
{
    class Program
    {
        static void Main(string[] args)
        {
            var packId = "TripleAApp";
            var version = "1.0.2";
            var releaseDir = @"E:\014\edit\SimpleAccountingAppNew\publish_v1.0.2_fixed";
            var outputDir = @"E:\014\edit\SimpleAccountingAppNew\Releases";

            Console.WriteLine($"Creating Velopack package...");
            Console.WriteLine($"PackId: {packId}");
            Console.WriteLine($"Version: {version}");
            Console.WriteLine($"ReleaseDir: {releaseDir}");
            Console.WriteLine($"OutputDir: {outputDir}");

            // Ensure output directory exists
            Directory.CreateDirectory(outputDir);

            // Use vpk pack command directly
            var psi = new ProcessStartInfo
            {
                FileName = "vpk",
                Arguments = $"pack --packId {packId} --packVersion {version} --packDir \"{releaseDir}\" --outputDir \"{outputDir}\" --mainExe TRIPLE.A.exe",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using var process = Process.Start(psi);
            if (process != null)
            {
                process.WaitForExit();
                var output = process.StandardOutput.ReadToEnd();
                var error = process.StandardError.ReadToEnd();
                Console.WriteLine(output);
                if (!string.IsNullOrEmpty(error))
                {
                    Console.WriteLine("ERROR: " + error);
                }
                Console.WriteLine($"Exit code: {process.ExitCode}");
            }

            Console.WriteLine("Package creation completed!");
        }
    }
}
