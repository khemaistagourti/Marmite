using Marmite.Application.Cooks;
using Marmite.Application.Cooks.ActivateCook;
using Marmite.Application.Cooks.CreateCook;
using Marmite.Application.Cooks.DeactivateCook;
using Marmite.Application.Cooks.RejectCook;
using Marmite.Application.Cooks.SuspendCook;
using Marmite.Application.Meals;
using Marmite.Application.Meals.CreateMealOffer;
using Marmite.Application.Meals.CreateMealPortion;
using Marmite.Application.Meals.MarkMealPortionReadyForPickup;
using Marmite.Application.Meals.PickupMealPortion;
using Marmite.Application.Meals.ReserveMealPortion;
using Marmite.Application.Meals.ReserveMealQuantity;
using Marmite.Application.Orders;
using Marmite.Application.Orders.AllocateOrderLine;
using Marmite.Application.Orders.CompleteOrder;
using Marmite.Application.Orders.ConfirmOrder;
using Marmite.Application.Orders.CreateOrder;
using Marmite.Application.Orders.GetOrder;
using Marmite.Application.Orders.MarkReadyForPickup;
using Marmite.Application.Users;
using Marmite.Application.Users.ActivateUser;
using Marmite.Application.Users.CreateUser;
using Marmite.Application.Users.DeactivateUser;
using Marmite.Application.Users.SuspendUser;
using Marmite.Infrastructure.Cooks;
using Marmite.Infrastructure.Meals;
using Marmite.Infrastructure.Orders;
using Marmite.Infrastructure.Users;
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
builder.Services.AddScoped<IMealPortionRepository, MealPortionRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<ICookRepository, CookRepository>();

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<ReserveMealQuantityHandler>();
builder.Services.AddScoped<CreateMealOfferHandler>();
builder.Services.AddScoped<AllocateOrderLineHandler>();
builder.Services.AddScoped<CreateOrderHandler>();
builder.Services.AddScoped<ConfirmOrderHandler>();
builder.Services.AddScoped<MarkReadyForPickupHandler>();
builder.Services.AddScoped<CompleteOrderHandler>();
builder.Services.AddScoped<GetOrderHandler>();


builder.Services.AddScoped<CreateMealPortionHandler>();
builder.Services.AddScoped<ReserveMealPortionHandler>();
builder.Services.AddScoped<MarkMealPortionReadyForPickupHandler>();
builder.Services.AddScoped<PickupMealPortionHandler>();


builder.Services.AddScoped<CreateCookHandler>();
builder.Services.AddScoped<ActivateCookHandler>();
builder.Services.AddScoped<SuspendCookHandler>();
builder.Services.AddScoped<RejectCookHandler>();
builder.Services.AddScoped<DeactivateCookHandler>();

builder.Services.AddScoped<CreateUserHandler>();
builder.Services.AddScoped<ActivateUserHandler>();
builder.Services.AddScoped<SuspendUserHandler>();
builder.Services.AddScoped<DeactivateUserHandler>();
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
