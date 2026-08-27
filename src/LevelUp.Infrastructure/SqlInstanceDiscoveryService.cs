using System.Diagnostics;
using Microsoft.Win32;

namespace LevelUp.Infrastructure;

public sealed class SqlInstanceDiscoveryService
{
    public IReadOnlyList<string> DiscoverLocalInstances()
    {
        var instances = new List<string>();

        AddUnique(instances, @"(localdb)\MSSQLLocalDB");
        AddUnique(instances, @".\SQLEXPRESS");
        AddUnique(instances, "(local)");
        AddUnique(instances, "localhost");

        AddFromRegistry(instances);
        AddFromLocalDbTool(instances);

        if (!string.IsNullOrWhiteSpace(Environment.MachineName))
            AddUnique(instances, Environment.MachineName);

        return instances
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static void AddFromRegistry(List<string> instances)
    {
        try
        {
            using var root = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Microsoft SQL Server");
            if (root?.GetValue("InstalledInstances") is not string[] installed)
                return;

            var machine = Environment.MachineName;
            foreach (var instance in installed)
            {
                if (string.IsNullOrWhiteSpace(instance))
                    continue;

                if (instance.Equals("MSSQLSERVER", StringComparison.OrdinalIgnoreCase))
                {
                    AddUnique(instances, machine);
                    AddUnique(instances, "(local)");
                    continue;
                }

                AddUnique(instances, $@".\{instance}");
                AddUnique(instances, $@"{machine}\{instance}");
                AddUnique(instances, $@"(local)\{instance}");
            }
        }
        catch
        {
            // Registry access may fail without elevation.
        }
    }

    private static void AddFromLocalDbTool(List<string> instances)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = "SqlLocalDB.exe",
                Arguments = "info",
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            });

            if (process is null)
                return;

            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit(5000);

            foreach (var line in output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
            {
                var name = line.Trim();
                if (string.IsNullOrWhiteSpace(name) || name.StartsWith("Name", StringComparison.OrdinalIgnoreCase))
                    continue;

                AddUnique(instances, $@"(localdb)\{name}");
            }
        }
        catch
        {
            // SqlLocalDB may not be installed.
        }
    }

    private static void AddUnique(List<string> instances, string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return;

        if (!instances.Contains(value, StringComparer.OrdinalIgnoreCase))
            instances.Add(value);
    }
}
