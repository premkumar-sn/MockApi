using Microsoft.AspNetCore.Http.Features;

namespace MockApi.Infrastructure;

/// <summary>
/// Intercepts /swagger/v1/swagger.json and rewrites "openapi":"3.0.4" → "3.0.1".
///
/// Microsoft.OpenApi 1.6.x (a transitive dependency of Swashbuckle 6.9) emits 3.0.4.
/// The Swagger UI bundled with Swashbuckle 6.x only recognises up to 3.0.1 and shows
/// "Unable to render this definition" for any higher patch version.
///
/// We disable response buffering on the feature level, capture the body by replacing
/// the response stream before the Swashbuckle middleware runs, then write the patched
/// bytes to the original stream.
/// </summary>
public class SwaggerVersionRewriteMiddleware
{
    private readonly RequestDelegate _next;

    public SwaggerVersionRewriteMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Path.StartsWithSegments("/swagger/v1/swagger.json"))
        {
            await _next(context);
            return;
        }

        // Disable any response buffering so we fully control the stream.
        var bufferingFeature = context.Features.Get<IHttpResponseBodyFeature>();
        bufferingFeature?.DisableBuffering();

        var originalBody = context.Response.Body;
        using var captureStream = new MemoryStream();
        context.Response.Body = captureStream;

        await _next(context);

        captureStream.Position = 0;
        var body = new StreamReader(captureStream).ReadToEnd();

        body = body
            .Replace("\"openapi\": \"3.0.4\"", "\"openapi\": \"3.0.1\"")
            .Replace("\"openapi\":\"3.0.4\"",   "\"openapi\":\"3.0.1\"");

        var bytes = System.Text.Encoding.UTF8.GetBytes(body);

        context.Response.Body = originalBody;
        context.Response.ContentLength = bytes.Length;
        await context.Response.Body.WriteAsync(bytes);
    }
}
