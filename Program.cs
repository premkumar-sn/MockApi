using Microsoft.AspNetCore.Mvc;
using MockApi.Services;
using Swashbuckle.AspNetCore.Swagger;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title       = "DARTS Mock API",
        Version     = "v1",
        Description = "Mock REST API for DARTS run submission and status tracking."
    });

    // Enable [SwaggerOperation] / [SwaggerResponse] attribute support.
    options.EnableAnnotations();

    // Include XML doc comments if present.
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = System.IO.Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (System.IO.File.Exists(xmlPath))
        options.IncludeXmlComments(xmlPath);
});

builder.Services.AddSingleton<RunStore>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    // Register our swagger.json endpoint BEFORE UseSwagger() so it takes priority.
    // Swashbuckle 6.9 uses Microsoft.OpenApi 1.6.x which emits "openapi":"3.0.4".
    // The bundled Swagger UI only recognises up to 3.0.1 and shows "Unable to render".
    app.MapGet("/swagger/v1/swagger.json", (
        [FromServices] ISwaggerProvider swaggerProvider) =>
    {
        var swagger = swaggerProvider.GetSwagger("v1");
        using var ms = new System.IO.MemoryStream();
        using var writer = new System.IO.StreamWriter(ms, leaveOpen: true);
        swagger.SerializeAsV3(new Microsoft.OpenApi.Writers.OpenApiJsonWriter(writer));
        writer.Flush();
        ms.Position = 0;
        var json = new System.IO.StreamReader(ms).ReadToEnd();
        json = json
            .Replace("\"openapi\": \"3.0.4\"", "\"openapi\": \"3.0.1\"")
            .Replace("\"openapi\":\"3.0.4\"",   "\"openapi\":\"3.0.1\"");
        return Results.Content(json, "application/json");
    }).ExcludeFromDescription();

    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "DARTS Mock API v1");
        c.RoutePrefix = "swagger";
    });
}

app.MapControllers();
app.Run();
