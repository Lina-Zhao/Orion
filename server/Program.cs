using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using server.Data;
using server.Middleware;
using server.Services;

var builder = WebApplication.CreateBuilder(args);

// Add authentication
var azureAdSection = builder.Configuration.GetSection("AzureAd");
var tenantId = azureAdSection["TenantId"];
var clientId = azureAdSection["ClientId"];
var authority = $"https://login.microsoftonline.com/{tenantId}/v2.0";
var audience = $"api://{clientId}";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = authority;
        options.Audience = audience;
        options.TokenValidationParameters.ValidateIssuer = true;
        options.TokenValidationParameters.ValidateAudience = true;
        options.TokenValidationParameters.ValidateLifetime = true;
    });

// Add CORS
var corsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowLocalWeb", policyBuilder =>
    {
        policyBuilder
            .WithOrigins(corsOrigins)
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials();
    });
});

// Add Entity Framework
builder.Services.AddScoped<ISqlTokenProvider, SqlTokenProvider>();
builder.Services.AddScoped<IUserContextService, UserContextService>();

builder.Services.AddDbContext<AppDbContext>((serviceProvider, options) =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    var tokenProvider = serviceProvider.GetRequiredService<ISqlTokenProvider>();
    
    options.UseSqlServer(connectionString)
        .AddInterceptors(new SqlConnectionInterceptor(tokenProvider));
});

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// Use CORS
app.UseCors("AllowLocalWeb");

app.UseAuthentication();
app.UseAuthorization();

// User context middleware
app.UseMiddleware<UserContextMiddleware>();

app.MapControllers();

// Seed database with migrations (optional: run manually via dotnet ef database update)
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    dbContext.Database.Migrate();
}

app.Run();

