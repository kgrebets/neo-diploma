using BuyKo.Data;
using BuyKo.Services;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

// Layers: Controllers -> Services -> DB services. See docs/architecture.md.
builder.Services.AddBuyKoServices();
builder.Services.AddBuyKoData();

var app = builder.Build();

app.UseExceptionHandler();   // unhandled exceptions -> ProblemDetails (RFC 7807)
app.UseStatusCodePages();    // empty 4xx/5xx responses -> ProblemDetails

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();               // /openapi/v1.json
    app.MapScalarApiReference();    // /scalar: interactive API docs
}

app.UseStaticFiles();               // wwwroot: category images
app.MapControllers();

app.Run();
