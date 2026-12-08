var builder = WebApplication.CreateBuilder(args);

// --- Services (dependency injection container) ---
builder.Services.AddControllers();
builder.Services.AddOpenApi(); // generates the OpenAPI document at /openapi/v1.json

var app = builder.Build();

// --- HTTP pipeline (middleware runs in this order) ---
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    // Swagger UI reads the document generated above. Open http://localhost:5215/swagger
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Next Level API v1"));
}
else
{
    app.UseHttpsRedirection();
}

app.UseAuthorization();
app.MapControllers();

app.Run();

// Makes Program visible to the test project (needed for WebApplicationFactory in M6).
public partial class Program;
