using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;
using Serilog;
using StarApp_Notifications.Middleware;
using StarApp_Notifications.Services;

var builder = WebApplication.CreateBuilder(args);

// Serilog Configuration
builder.Host.UseSerilog((context, config) =>
{
    config.ReadFrom.Configuration(context.Configuration);
});

// Firebase Configuration
var firebaseServiceAccountPath = builder.Configuration["Firebase:ServiceAccountPath"];
if (string.IsNullOrWhiteSpace(firebaseServiceAccountPath))
{
    throw new InvalidOperationException("Firebase:ServiceAccountPath is not configured in appsettings.json");
}

FirebaseApp.Create(new AppOptions
{
    Credential = GoogleCredential.FromFile(firebaseServiceAccountPath)
});

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Register application services
builder.Services.AddScoped<INotificationService, FirebaseNotificationService>();
builder.Services.AddScoped<IFcmTokenService, FcmTokenService>();

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Global exception handling middleware
app.UseMiddleware<GlobalExceptionMiddleware>();

app.UseHttpsRedirection();
app.UseAuthorization();
app.UseSerilogRequestLogging();
app.MapControllers();

app.Run();
