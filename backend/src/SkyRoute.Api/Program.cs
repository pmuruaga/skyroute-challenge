using System.Text.Json.Serialization;
using SkyRoute.Api.Middleware;
using SkyRoute.Application.Bookings;
using SkyRoute.Application.Flights;
using SkyRoute.Application.Validation;
using SkyRoute.Infrastructure;
using Swashbuckle.AspNetCore.SwaggerUI;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddOpenApi();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<FlightSearchService>();
builder.Services.AddScoped<BookingService>();
builder.Services.AddScoped<SearchFlightsRequestValidator>();
builder.Services.AddScoped<CreateBookingRequestValidator>();
builder.Services.AddScoped<DocumentNumberValidator>();
builder.Services.AddInfrastructure();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("http://localhost:4200")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "SkyRoute v1");
    });
}

if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();

app.UseCors();
app.UseExceptionHandler();
app.UseAuthorization();
app.MapControllers();

app.Run();
