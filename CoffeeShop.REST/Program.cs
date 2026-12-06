using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using CoffeeShop.Infrastructure;
using CoffeeShop.Infrastructure.Models;
using CoffeeShop.Infrastructure.Repositories;
using CoffeeShop.Infrastructure.Services;
using DbBarista = CoffeeShop.Infrastructure.Models.BaristaModel;
using DbBeverage = CoffeeShop.Infrastructure.Models.BeverageModel;
using DbOrderReceipt = CoffeeShop.Infrastructure.Models.OrderReceiptModel;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

string dbPath = Path.Combine(builder.Environment.ContentRootPath, "coffeeshop.db");
builder.Services.AddDbContext<CoffeeShopContext>(options =>
{
    options.UseSqlite($"Data Source={dbPath}");
});

builder.Services.AddAuthorization();
builder.Services.AddIdentityApiEndpoints<CoffeeShopUser>(options =>
    {
        options.Password.RequireDigit = true;
        options.Password.RequiredLength = 6;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<CoffeeShopContext>();

builder.Services.AddScoped<IRepository<DbBarista>, Repository<DbBarista>>();
builder.Services.AddScoped<IRepository<DbBeverage>, Repository<DbBeverage>>();
builder.Services.AddScoped<IRepository<DbOrderReceipt>, Repository<DbOrderReceipt>>();

builder.Services.AddScoped<ICrudServiceAsync<DbBarista>, CrudServiceDbAsync<DbBarista>>();
builder.Services.AddScoped<ICrudServiceAsync<DbBeverage>, CrudServiceDbAsync<DbBeverage>>();
builder.Services.AddScoped<ICrudServiceDbAsync<DbBarista>, CrudServiceDbAsync<DbBarista>>();
builder.Services.AddScoped<ICrudServiceDbAsync<DbBeverage>, CrudServiceDbAsync<DbBeverage>>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "CoffeeShop REST API",
        Version = "v1",
        Description = "RESTful API з ASP.NET Core Identity (Лабораторна робота №5)"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "Opaque/JWT",
        In = ParameterLocation.Header,
        Description = "Вставте accessToken, отриманий з POST /login (без слова Bearer)"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<CoffeeShopContext>();
    await context.Database.EnsureCreatedAsync();

    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<CoffeeShopUser>>();

    string[] roles = ["Admin", "Barista", "Customer"];
    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            await roleManager.CreateAsync(new IdentityRole(role));
        }
    }

    await SeedUserAsync(userManager, "admin@coffeeshop.ua", "Admin123", "Адміністратор Кав'ярні", "Admin");
    await SeedUserAsync(userManager, "barista@coffeeshop.ua", "Barista123", "Олександр Бариста", "Barista");
    await SeedUserAsync(userManager, "customer@coffeeshop.ua", "Customer123", "Анна Клієнт", "Customer");

    if (!await context.Baristas.AnyAsync())
    {
        context.Baristas.AddRange(
            new DbBarista { FullName = "Олександр Коваленко", ExperienceYears = 4, Shift = "Ранок", HourlyRate = 160.00m, IsCertified = true },
            new DbBarista { FullName = "Марія Шевченко", ExperienceYears = 2, Shift = "Вечір", HourlyRate = 135.50m, IsCertified = false },
            new DbBarista { FullName = "Дмитро Мельник", ExperienceYears = 5, Shift = "Ранок", HourlyRate = 180.00m, IsCertified = true }
        );
        await context.SaveChangesAsync();
    }

    if (!await context.Beverages.AnyAsync())
    {
        context.Beverages.AddRange(
            new DbBeverage { Name = "Капучино Класичний", Price = 75.00m, VolumeMl = 250, IsAvailable = true },
            new DbBeverage { Name = "Еспресо Допіо", Price = 55.00m, VolumeMl = 60, IsAvailable = true },
            new DbBeverage { Name = "Чорний чай з бергамотом", Price = 60.00m, VolumeMl = 350, IsAvailable = true },
            new DbBeverage { Name = "Лате Карамель", Price = 85.00m, VolumeMl = 300, IsAvailable = true }
        );
        await context.SaveChangesAsync();
    }
}

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "CoffeeShop REST API v1");
    c.RoutePrefix = string.Empty;
});

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapIdentityApi<CoffeeShopUser>();

app.MapControllers();

app.Run();

static async Task SeedUserAsync(
    UserManager<CoffeeShopUser> userManager,
    string email,
    string password,
    string fullName,
    string role)
{
    var existingUser = await userManager.FindByEmailAsync(email);
    if (existingUser == null)
    {
        var user = new CoffeeShopUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            EmailConfirmed = true
        };
        var result = await userManager.CreateAsync(user, password);
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(user, role);
        }
    }
}
