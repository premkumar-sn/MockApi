namespace MockApi.Models;

public class SubmitRunFormRequest
{
    [Microsoft.AspNetCore.Mvc.FromForm(Name = "instructions")]
    public string Instructions { get; set; } = string.Empty;

    [Microsoft.AspNetCore.Mvc.FromForm(Name = "run_id")]
    public string? RunId { get; set; }

    [Microsoft.AspNetCore.Mvc.FromForm(Name = "file")]
    public Microsoft.AspNetCore.Http.IFormFile? File { get; set; }
}

public class SubmitRunRequest
{
    [System.Text.Json.Serialization.JsonPropertyName("instructions")]
    public string Instructions { get; set; } = string.Empty;

    [System.Text.Json.Serialization.JsonPropertyName("run_id")]
    public string? RunId { get; set; }
}

public class RunResponse
{
    [System.Text.Json.Serialization.JsonPropertyName("run_id")]
    public string RunId { get; set; } = string.Empty;

    [System.Text.Json.Serialization.JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;

    [System.Text.Json.Serialization.JsonPropertyName("progress_percentage")]
    public int ProgressPercentage { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    [System.Text.Json.Serialization.JsonPropertyName("submitted_at")]
    public DateTime? SubmittedAt { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("started_at")]
    public DateTime? StartedAt { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("completed_at")]
    public DateTime? CompletedAt { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("failed_at")]
    public DateTime? FailedAt { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("cancelled_at")]
    public DateTime? CancelledAt { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("status_url")]
    public string? StatusUrl { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("result_url")]
    public string? ResultUrl { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("download_file")]
    public bool DownloadFile { get; set; }
}
