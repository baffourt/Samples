using Microsoft.EntityFrameworkCore;
using LetterGeneratorApp.Data;
using LetterGeneratorApp.Services;
using LetterGeneratorApp.Models.Entities;

var builder = WebApplication.CreateBuilder(args);

// Configure SQL Server Database connection
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") 
    ?? "Server=(localdb)\\MSSQLLocalDB;Database=LetterGeneratorDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// Register Core Application Services
builder.Services.AddScoped<IPdfService, PdfService>();
builder.Services.AddScoped<ITemplateService, TemplateService>();
builder.Services.AddScoped<IAcroFieldService, AcroFieldService>();
builder.Services.AddScoped<IUploadService, UploadService>();
builder.Services.AddScoped<IPreviewService, PreviewService>();
builder.Services.AddScoped<ILetterGenerationService, LetterGenerationService>();

// Add services to the container.
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Auto-migration only. No bundled default templates are seeded — the app starts
// with an empty template library, and users build it entirely by uploading their
// own PDF templates via the Template Library's Upload flow. Any AcroFields present
// in an uploaded PDF are auto-detected on upload (see UploadService).
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    db.Database.EnsureCreated();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
