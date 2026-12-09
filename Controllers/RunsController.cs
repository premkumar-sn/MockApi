using Microsoft.AspNetCore.Mvc;
using MockApi.Models;
using MockApi.Services;
using Swashbuckle.AspNetCore.Annotations;

namespace MockApi.Controllers;

[ApiController]
[Route("api/v1/runs")]
public class RunsController : ControllerBase
{
    private readonly RunStore _store;
    private readonly ILogger<RunsController> _logger;

    public RunsController(RunStore store, ILogger<RunsController> logger)
    {
        _store  = store;
        _logger = logger;
    }

    // -------------------------------------------------------------------------
    // POST api/v1/runs
    // -------------------------------------------------------------------------
    /// <summary>Submit a new run.</summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [Produces("application/json")]
    [SwaggerOperation(
        Summary     = "Submit a new run",
        Description = "Send `instructions` and optional `run_id` as individual form fields alongside the `file` attachment.")]
    [SwaggerResponse(202, "Run accepted", typeof(RunResponse), "application/json")]
    [SwaggerResponse(400, "Bad request")]
    public async Task<IActionResult> SubmitRun([FromForm] SubmitRunFormRequest form)
    {
        if (string.IsNullOrWhiteSpace(form.Instructions))
            return BadRequest(new { error = "instructions is required." });

        if (form.File is null || form.File.Length == 0)
            return BadRequest(new { error = "A non-empty file attachment is required." });

        // Drain the file stream (simulate ingestion).
        await using var stream = form.File.OpenReadStream();
        await stream.CopyToAsync(Stream.Null);

        var request = new SubmitRunRequest
        {
            Instructions = form.Instructions,
            RunId = string.IsNullOrWhiteSpace(form.RunId) ? null : form.RunId.Trim()
        };

        var runId = (string.IsNullOrWhiteSpace(request.RunId) || request.RunId == "0") ? Guid.NewGuid().ToString() : request.RunId;
        var response = _store.Create(runId, request);

        _logger.LogInformation("Run {RunId} submitted", runId);

        return AcceptedAtAction(
            nameof(GetRunStatus),
            new { run_id = runId },
            response);
    }

    // -------------------------------------------------------------------------
    // GET api/v1/runs/{run_id}
    // -------------------------------------------------------------------------
    /// <summary>Get the status of a run.</summary>
    [HttpGet("{run_id}")]
    [Produces("application/json")]
    [SwaggerOperation(
        Summary     = "Get run status",
        Description = "Returns the current status of the run. Successive calls advance the status through ACCEPTED → PROCESSING → COMPLETED.")]
    [SwaggerResponse(200, "Run status", typeof(RunResponse), "application/json")]
    [SwaggerResponse(404, "Run not found")]
    public IActionResult GetRunStatus(string run_id)
    {
        var response = _store.GetOrAdvanceStatus(run_id);
        if (response is null)
            return NotFound(new { error = $"Run '{run_id}' not found." });

        _logger.LogInformation("Run {RunId} status queried → {Status}", run_id, response.Status);
        return Ok(response);
    }

    // -------------------------------------------------------------------------
    // GET api/v1/runs/{run_id}/result
    // -------------------------------------------------------------------------
    /// <summary>Download the result of a completed run.</summary>
    [HttpGet("{run_id}/result")]
    [Produces("application/zip")]
    [SwaggerOperation(
        Summary     = "Get run result",
        Description = "Downloads the transformed output as a ZIP file. Only available once the run status is COMPLETED.")]
    [SwaggerResponse(200, "ZIP file containing the transformed output", ContentTypes = new[] { "application/zip" })]
    [SwaggerResponse(404, "Run not found", typeof(object), "application/json")]
    [SwaggerResponse(409, "Run not yet completed", typeof(object), "application/json")]
    public IActionResult GetRunResult(string run_id)
    {
        if (!_store.Exists(run_id))
            return NotFound(new { error = $"Run '{run_id}' not found." });

        var status = _store.GetOrAdvanceStatus(run_id);
        if (status is null)
            return NotFound(new { error = $"Run '{run_id}' not found." });

        if (status.Status != RunStatus.Completed)
            return Conflict(new
            {
                error  = $"Run '{run_id}' is not completed yet.",
                status = status.Status
            });

        var zipBytes = BuildSyntheticZip();

        _logger.LogInformation("Run {RunId} result downloaded ({Bytes} bytes)", run_id, zipBytes.Length);

        return File(
            zipBytes,
            "application/zip",
            $"transformed_project_{run_id}.zip");
    }

    // -------------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------------
    private static byte[] BuildSyntheticZip()
    {
        const string pysparkCode =
            "from pyspark.sql import functions as F\n" +
            "\n" +
            "result_df = employees_df \\\n" +
            "    .groupBy(\"department_id\") \\\n" +
            "    .agg(\n" +
            "        F.count(\"employee_id\").alias(\"employee_count\"),\n" +
            "        F.avg(\"salary\").alias(\"average_salary\")\n" +
            "    )\n" +
            "\n" +
            "result_df.show()\n";

        using var ms = new System.IO.MemoryStream();

        using (var archive = new System.IO.Compression.ZipArchive(ms, System.IO.Compression.ZipArchiveMode.Create, leaveOpen: true))
        {
            var entry = archive.CreateEntry("transformed_script.py");
            using var writer = new System.IO.StreamWriter(entry.Open());
            writer.Write(pysparkCode);
        } // archive disposed here — finalises the ZIP central directory before we read ms

        return ms.ToArray();
    }
}
