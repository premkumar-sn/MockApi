using MockApi.Models;
using System.Collections.Concurrent;

namespace MockApi.Services;

/// <summary>
/// Thread-safe in-memory store for run state.
/// Each call to GetOrAdvanceStatus cycles the run through ACCEPTED → PROCESSING → COMPLETED
/// so that repeated GET requests show realistic progression.
/// </summary>
public class RunStore
{
    private record RunEntry(RunResponse Response, int CallCount);

    private readonly ConcurrentDictionary<string, RunEntry> _runs = new();

    // Statuses returned on successive GET calls (after the initial POST).
    private static readonly string[] StatusProgression =
    [
        RunStatus.Processing,
        RunStatus.Processing,
        RunStatus.Completed
    ];

    public RunResponse Create(string runId, SubmitRunRequest request)
    {
        var now = DateTime.UtcNow;
        var response = new RunResponse
        {
            RunId       = runId,
            Status      = RunStatus.Accepted,
            ProgressPercentage = 0,
            Message     = "Transformation request accepted",
            SubmittedAt = now,
            StartedAt   = null,
            CompletedAt = null,
            FailedAt    = null,
            CancelledAt = null,
            StatusUrl   = $"/api/v1/runs/{runId}",
            ResultUrl   = $"/api/v1/runs/{runId}/result",
            DownloadFile = false
        };

        _runs[runId] = new RunEntry(response, 0);
        return response;
    }

    /// <summary>
    /// Returns the current state of the run, advancing the status on each call
    /// so that GET requests show progression: ACCEPTED → PROCESSING → COMPLETED.
    /// </summary>
    public RunResponse? GetOrAdvanceStatus(string runId)
    {
        if (!_runs.TryGetValue(runId, out var entry))
            return null;

        var callCount = entry.CallCount;
        var current   = entry.Response;

        string newStatus       = callCount < StatusProgression.Length
                                 ? StatusProgression[callCount]
                                 : RunStatus.Completed;

        int    newProgress     = newStatus switch
        {
            RunStatus.Accepted   => 0,
            RunStatus.Processing => Math.Min(30 + callCount * 20, 90),
            RunStatus.Completed  => 100,
            RunStatus.Failed     => current.ProgressPercentage,
            _                    => current.ProgressPercentage
        };

        DateTime? startedAt    = newStatus is RunStatus.Processing or RunStatus.Completed or RunStatus.Failed
                                 ? current.StartedAt ?? DateTime.UtcNow
                                 : null;
        DateTime? completedAt  = newStatus == RunStatus.Completed ? DateTime.UtcNow : null;
        DateTime? failedAt     = newStatus == RunStatus.Failed     ? DateTime.UtcNow : null;

        string message = newStatus switch
        {
            RunStatus.Accepted   => current.Message,
            RunStatus.Processing => "Converting SQL into PySpark",
            RunStatus.Completed  => "Transformation completed successfully",
            RunStatus.Failed     => "Transformation failed",
            _                    => current.Message
        };

        var updated = new RunResponse
        {
            RunId              = current.RunId,
            Status             = newStatus,
            ProgressPercentage = newProgress,
            Message            = message,
            SubmittedAt        = current.SubmittedAt,
            StartedAt          = startedAt,
            CompletedAt        = completedAt,
            FailedAt           = failedAt,
            CancelledAt        = current.CancelledAt,
            StatusUrl          = null,   // not included in status response
            ResultUrl          = current.ResultUrl,
            DownloadFile       = newStatus == RunStatus.Completed
        };

        _runs[runId] = new RunEntry(updated, callCount + 1);
        return updated;
    }

    public bool Exists(string runId) => _runs.ContainsKey(runId);
}

public static class RunStatus
{
    public const string Accepted   = "ACCEPTED";
    public const string Processing = "PROCESSING";
    public const string Completed  = "COMPLETED";
    public const string Failed     = "FAILED";
    public const string Cancelled  = "CANCELLED";
}
