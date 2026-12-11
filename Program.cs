using RiyaziyyatLab.Components;
using System.Text.Json;
using RiyaziyyatLab.Services;
using Microsoft.EntityFrameworkCore;
using RiyaziyyatLab.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddSingleton<ContentService>();
builder.Services.AddSingleton<AnswerCheckService>();
builder.Services.AddScoped<ProgressService>();
builder.Services.AddScoped<ReviewService>();
builder.Services.AddScoped<ThemeService>();
builder.Services.AddDbContextFactory<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));
//var jsonPath = Path.Combine(builder.Environment.ContentRootPath, "Data", "riyaziyyat-content.json");
//var jsonText = File.ReadAllText(jsonPath);
//var content = JsonSerializer.Deserialize<ContentRoot>(jsonText,
//    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

//System.Diagnostics.Debug.WriteLine($"Dərs: {content!.Lessons.Count}, Məşq: {content.Questions.Count}, " +
//                  $"Test: {content.Quiz.Count}, Material: {content.Materials.Count}, " +
//                  $"Nəzəriyyə qrupu: {content.Theory.Count}");

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<AppDbContext>>();
    using var db = factory.CreateDbContext();

    db.Database.Migrate();
    DbInitializer.Seed(db, app.Environment.ContentRootPath);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();


app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
