using Marmite.Application.Meals;
using Marmite.Application.Meals.CreateMealOffer;
using Marmite.Application.Meals.ReserveMealQuantity;
using Marmite.Infrastructure.Meals;
using Marmite.Persistence.Database;
using Microsoft.EntityFrameworkCore;
 var builder = WebApplication.CreateBuilder(args);
Console.WriteLine(
    $"ENV={builder.Environment.EnvironmentName} | " +
    $"CONNECTION={builder.Configuration.GetConnectionString("MarmiteDatabase")}");

builder.Services.AddDbContext<MarmiteDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("MarmiteDatabase")));

builder.Services.AddScoped<IMealOfferRepository, MealOfferRepository>();
builder.Services.AddScoped<ReserveMealQuantityHandler>();
builder.Services.AddScoped<CreateMealOfferHandler>();
// Services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

var app = builder.Build();

// Pipeline
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapControllers();

app.Run();
