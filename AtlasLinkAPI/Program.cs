using Microsoft.EntityFrameworkCore;
using AtlasLinkAPI.Data;
using AtlasLinkAPI.Models;
using AtlasLinkAPI.Service;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    if (db.Database.IsSqlServer())
    {
        // Това трябва да създаде DB + таблици (ако има миграции)
        // Ако нямаш миграции -> първо Add-Migration + Update-Database
        db.Database.Migrate();
    }
    else
    {
        db.Database.EnsureCreated();
    }

    // Seed admin - изпълнява се САМО след като вече има schema
    if (db.Database.CanConnect())
    {
        // Ако таблицата Users още не съществува (нямаш миграции), това ще гръмне.
        // Затова ти трябва миграция.
        if (!db.Users.Any(u => u.Role == UserRole.Admin))
        {
            var ps = new PasswordService();
            db.Users.Add(new User
            {
                UserName = "admin",
                DisplayName = "Administrator",
                Email = "admin@atlaslink.local",
                Bio = "System admin",
                Role = UserRole.Admin,
                PasswordHash = Convert.FromBase64String(ps.HashPassword("admin123"))
            });
            db.SaveChanges();
        }
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseCors("AllowFrontend");

app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program { }
