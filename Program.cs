var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddControllers();

var app = builder.Build();

// Exception handling middleware for consistent JSON error responses
app.Use(async (context, next) =>
{
    try
    {
        await next.Invoke();
    }
    catch (Exception ex)
    {
        context.Response.StatusCode = 500;
        context.Response.ContentType = "application/json";
        var errorResponse = System.Text.Json.JsonSerializer.Serialize(new { error = "Internal server error." });
        await context.Response.WriteAsync(errorResponse);
        Console.WriteLine($"Unhandled exception: {ex.Message}");
    }
});

// Add logging middleware for HTTP method, path, and response status code
app.Use(async (context, next) =>
{
    await next.Invoke();
    var method = context.Request.Method;
    var path = context.Request.Path;
    var statusCode = context.Response.StatusCode;
    Console.WriteLine($"HTTP {method} {path} responded {statusCode}");
});

// Token validation middleware
app.Use(async (context, next) =>
{
    // Example: Expect token in Authorization header as "Bearer {token}"
    var authHeader = context.Request.Headers["Authorization"].ToString();
    if (string.IsNullOrWhiteSpace(authHeader) || !authHeader.StartsWith("Bearer "))
    {
        context.Response.StatusCode = 401;
        context.Response.ContentType = "application/json";
        var errorResponse = System.Text.Json.JsonSerializer.Serialize(new { error = "Unauthorized: Missing or invalid token." });
        await context.Response.WriteAsync(errorResponse);
        return;
    }

    var token = authHeader.Substring("Bearer ".Length).Trim();

    // Simple token validation logic (replace with your own validation)
    if (token != "your_valid_token_here")
    {
        context.Response.StatusCode = 401;
        context.Response.ContentType = "application/json";
        var errorResponse = System.Text.Json.JsonSerializer.Serialize(new { error = "Unauthorized: Invalid token." });
        await context.Response.WriteAsync(errorResponse);
        return;
    }

    await next.Invoke();
});

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapControllers();

app.Run();