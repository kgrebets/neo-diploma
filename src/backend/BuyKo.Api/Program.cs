using BuyKo.Data;
using BuyKo.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(options =>
    // Validation error keys use JSON names ("email"), so the frontend can map them to form fields.
    options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider()));
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

// Session = HttpOnly cookie. SameSite=Strict plus JSON-only endpoints protect against CSRF;
// the API answers 401/403 instead of redirecting to a login page.
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "buyko.auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromDays(14);
        options.SlidingExpiration = true;
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization();

// Layers: Controllers -> Services -> DB services. See docs/architecture.md.
builder.Services.AddBuyKoServices();
builder.Services.AddBuyKoData();

var app = builder.Build();

// Development: apply migrations and seed the demo catalog (Database section of appsettings.Development.json).
await app.Services.InitializeBuyKoDatabaseAsync();

app.UseExceptionHandler();  // unhandled exceptions -> ProblemDetails (RFC 7807)
app.UseStatusCodePages();    // empty 4xx/5xx responses -> ProblemDetails

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();               // /openapi/v1.json
    app.MapScalarApiReference();    // /scalar: interactive API docs
}

app.UseStaticFiles();               // wwwroot: category images; in production also the built Angular app
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Production serves the Angular SPA from wwwroot (the deploy workflow copies the build there): any route that is not
// a file goes to index.html, so /product/4 opens on reload. Unknown API routes stay 404 ProblemDetails.
// In development wwwroot has no index.html and SpaProxy serves the app from the Angular dev server instead.
app.MapFallback("api/{**path}", () => Results.NotFound());
app.MapFallbackToFile("index.html");

app.Run();
