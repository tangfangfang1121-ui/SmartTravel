using Microsoft.EntityFrameworkCore;
using SmartTravel.Api.Data;
using SmartTravel.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// --- 1. Register Services ---
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHttpClient();
builder.Services.AddScoped<RouteService>();

// [New] Configure Database
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

// [New] Configure CORS for web client access
builder.Services.AddCors(options => {
    options.AddPolicy("OpenPolicy", b => b.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

var app = builder.Build();

// --- 2. Configure Request Pipeline ---
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(); // Default configuration is usually more stable than manually specifying json path
}

// app.UseHttpsRedirection(); // Security enhancement
app.UseCors("OpenPolicy");   // Must be before Authorization
app.UseAuthorization();
app.MapControllers();

app.Run();