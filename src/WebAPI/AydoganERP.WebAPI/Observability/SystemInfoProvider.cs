using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;

namespace AydoganERP.WebAPI.Observability;

public sealed record DiskInfoDto(string Name, double TotalGb, double FreeGb, double UsedPercent);

public sealed record ServerInfoDto(
    string MachineName,
    string OsDescription,
    string OsArchitecture,
    int ProcessorCount,
    IReadOnlyList<DiskInfoDto> Disks);

public sealed record RuntimeInfoDto(
    string FrameworkDescription,
    double WorkingSetMb,
    double GcHeapMb,
    int Gen0Collections,
    int Gen1Collections,
    int Gen2Collections,
    int ThreadCount,
    int ThreadPoolAvailableWorkerThreads,
    int ThreadPoolMaxWorkerThreads,
    long ThreadPoolPendingWorkItems,
    double ProcessCpuPercent);

public sealed record SystemInfoDto(
    string ServiceName,
    string Version,
    string Environment,
    DateTime StartedAtUtc,
    long UptimeSeconds,
    ServerInfoDto Server,
    RuntimeInfoDto Runtime);

public sealed class SystemInfoProvider
{
    private readonly object _cpuLock = new();
    private TimeSpan _lastCpuTime;
    private DateTime _lastSampleUtc;

    public DateTime StartedAtUtc { get; }

    public SystemInfoProvider()
    {
        StartedAtUtc = DateTime.UtcNow;
        using var process = Process.GetCurrentProcess();
        _lastCpuTime = process.TotalProcessorTime;
        _lastSampleUtc = StartedAtUtc;
    }

    public SystemInfoDto GetInfo(IHostEnvironment env, OpenTelemetryOptions otelOptions)
    {
        var now = DateTime.UtcNow;
        var assembly = Assembly.GetEntryAssembly() ?? typeof(SystemInfoProvider).Assembly;
        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? assembly.GetName().Version?.ToString()
            ?? "unknown";

        using var process = Process.GetCurrentProcess();
        var workingSetMb = Math.Round(process.WorkingSet64 / 1024d / 1024d, 2);
        var gcHeapMb = Math.Round(GC.GetTotalMemory(false) / 1024d / 1024d, 2);
        var threadCount = process.Threads.Count;
        var cpuPercent = SampleCpuPercent(process.TotalProcessorTime, now);

        ThreadPool.GetAvailableThreads(out var availableWorkers, out _);
        ThreadPool.GetMaxThreads(out var maxWorkers, out _);

        var server = new ServerInfoDto(
            Environment.MachineName,
            RuntimeInformation.OSDescription,
            RuntimeInformation.OSArchitecture.ToString(),
            Environment.ProcessorCount,
            GetDisks());

        var runtime = new RuntimeInfoDto(
            RuntimeInformation.FrameworkDescription,
            workingSetMb,
            gcHeapMb,
            GC.CollectionCount(0),
            GC.CollectionCount(1),
            GC.CollectionCount(2),
            threadCount,
            availableWorkers,
            maxWorkers,
            ThreadPool.PendingWorkItemCount,
            cpuPercent);

        return new SystemInfoDto(
            otelOptions.ServiceName,
            version,
            env.EnvironmentName,
            StartedAtUtc,
            (long)Math.Max(0, (now - StartedAtUtc).TotalSeconds),
            server,
            runtime);
    }

    private double SampleCpuPercent(TimeSpan currentCpuTime, DateTime nowUtc)
    {
        lock (_cpuLock)
        {
            var elapsedMs = (nowUtc - _lastSampleUtc).TotalMilliseconds;
            if (elapsedMs < 100)
            {
                return 0;
            }

            var cpuUsedMs = (currentCpuTime - _lastCpuTime).TotalMilliseconds;
            _lastCpuTime = currentCpuTime;
            _lastSampleUtc = nowUtc;

            var percent = cpuUsedMs / (elapsedMs * Environment.ProcessorCount) * 100d;
            return Math.Round(Math.Clamp(percent, 0d, 100d), 2);
        }
    }

    private static IReadOnlyList<DiskInfoDto> GetDisks()
    {
        var disks = new List<DiskInfoDto>();
        foreach (var drive in DriveInfo.GetDrives())
        {
            try
            {
                if (!drive.IsReady || drive.DriveType != DriveType.Fixed || drive.TotalSize <= 0)
                {
                    continue;
                }

                var totalGb = Math.Round(drive.TotalSize / 1024d / 1024d / 1024d, 2);
                var freeGb = Math.Round(drive.AvailableFreeSpace / 1024d / 1024d / 1024d, 2);
                var usedPercent = Math.Round((double)(drive.TotalSize - drive.AvailableFreeSpace) / drive.TotalSize * 100d, 2);
                disks.Add(new DiskInfoDto(drive.Name, totalGb, freeGb, usedPercent));
            }
            catch
            {
                // Skip drives that cannot be queried in restricted container environments.
            }
        }

        return disks;
    }
}
