using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using RiyaziyyatLab.Components;
using RiyaziyyatLab.Data;
using RiyaziyyatLab.Models;
using RiyaziyyatLab.Services;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;


var builder = WebApplication.CreateBuilder(args);
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
{
    throw new InvalidOperationException(
        "Jwt:Key təyin olunmayıb və ya 32 simvoldan qısadır. " +
        "dotnet user-secrets set \"Jwt:Key\" \"uzun-tesadufi-aciq\" əmri ilə təyin edin.");
}
// === Servislərin Qeydiyyatı ===
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddControllers();
builder.Services.AddScoped<ContentService>();
builder.Services.AddSingleton<AnswerCheckService>();
builder.Services.AddScoped<ProgressService>();
builder.Services.AddScoped<ReviewService>();
builder.Services.AddScoped<ThemeService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.Configuration["BaseUrl"] ?? "https://localhost:7032/") });

builder.Services.AddDbContextFactory<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!))
        };
    });
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("auth", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Zəhmət olmasa tokeni daxil edin",
        Name = "Authorization", // Başlıq adı mütləq "Authorization" olmalıdır
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http, // ApiKey deyil, Http
        BearerFormat = "JWT",
        Scheme = "bearer" // Swagger avtomatik "Bearer " əlavə edəcək
    });

    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// === Bazanın Yoxlanılması və Seed ===
using (var scope = app.Services.CreateScope())
{
    var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<AppDbContext>>();
    using var db = factory.CreateDbContext();

    db.Database.Migrate();
    DbInitializer.Seed(db, app.Environment.ContentRootPath, app.Configuration);
    if (!db.Subjects.Any())
    {
        db.Subjects.AddRange(
            new Subject { Name = "Diferensial tənliklər", Category = "Əsas fənn (Bakalavr)", Icon = "📈" },
            new Subject { Name = "Xətti cəbr və həndəsə", Category = "Əsas fənn (Bakalavr)", Icon = "📐" },
            new Subject { Name = "Riyazi analiz", Category = "Əsas fənn (Bakalavr)", Icon = "∫" },
            new Subject { Name = "Diskret riyaziyyat", Category = "İxtisas fənni (Bakalavr)", Icon = "🔢" },
            new Subject { Name = "Ehtimal nəzəriyyəsi və riyazi statistika", Category = "İxtisas fənni (Bakalavr)", Icon = "🎲" },
            new Subject { Name = "Hesablama riyaziyyatı", Category = "Tətbiqi riyaziyyat (Bakalavr)", Icon = "🧮" }
        );
        db.SaveChanges();
    }
}

// === Middleware-lər ===
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
var uploadsPath = Path.Combine(app.Environment.ContentRootPath, "Uploads");
Directory.CreateDirectory(uploadsPath);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadsPath),
    RequestPath = "/uploads"
});
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();
app.MapControllers();

app.Run();