var builder = WebApplication.CreateBuilder(args);

// Add basic support
builder.Services.AddAuthorization();
builder.Services.AddControllers();

// Configure CORS Policy
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

app.UseRouting();

// Enable CORS
app.UseCors("AllowAll");

app.UseAuthorization();

app.MapGet("/", () => "Banking System Backend Running");

app.Run();
