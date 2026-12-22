var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<OrderStore>();
builder.Services.AddSingleton<IPaymentGateway, HttpPaymentGateway>();
var app = builder.Build();

app.MapGet("/orders/{id:guid}", (Guid id, OrderStore store) =>
    store.Find(id) is { } order ? Results.Ok(order) : Results.NotFound());

app.MapGet("/orders", (OrderStore store) => store.All());

app.Run();
