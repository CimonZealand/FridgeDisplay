using FridgeAid.Api.Data;
using FridgeDisplay.Models;
using FridgeDisplay.Repositories;
using FridgeDisplay.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddAuthentication();

// CORS - backenden skal give tilladelse til frontenden, fordi frontenden kører på en anden origin
builder.Services.AddCors(options =>  // slår CORS-funktionen til i API'et
{
    options.AddPolicy("AllowAll", policy =>  // laver en regel med navnet "AllowAll", som bruges senere
    {
        policy.AllowAnyOrigin()    // alle websider (origins) må kalde API'et
              .AllowAnyMethod()    // alle HTTP-metoder er tilladt (GET, POST, DELETE…)
              .AllowAnyHeader();   // alle headers er tilladt (fx Content-Type og Authorization)
    });
});

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

//Swagger implementering
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<FridgeAidDbContext>(options =>
    options.UseMySQL(builder.Configuration.GetConnectionString("FridgeAidDb")));

if (builder.Configuration.GetValue<bool>("Measurements:UseTestData"))
{
    builder.Services.AddSingleton<IMeasurementRepo>(new MeasurementsRepoList(includesTestData: true));
}
else
{
    builder.Services.AddScoped<IMeasurementRepo, MeasurementRepoDB>();
}

//builder.Services.AddSingleton<IIntervalRepo>(new IntervalRepoList());

builder.Services.AddScoped<IIntervalRepo, IntervalRepoDB>(); // vi har ikke IntervalRepoDB endnu :) 

//builder.Services.AddSingleton<IAdminRepo>(new AdminRepoList(includesTestData: true));
builder.Services.AddScoped<IAdminRepo, AdminRepoDB>();

var app = builder.Build();


//oprettelse af admin, hvis der ikke allerede findes en.
using (IServiceScope scope = app.Services.CreateScope())
{
    IAdminRepo adminRepo = scope.ServiceProvider.GetRequiredService<IAdminRepo>();
    LoginService loginService = scope.ServiceProvider.GetRequiredService<LoginService>();
    ILogger logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    AdminSeeder.Seed(adminRepo, loginService, builder.Configuration, logger);
}



//Cors
app.UseCors("AllowAll");

//Swagger
app.UseSwagger();
app.UseSwaggerUI();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

//Når vi skal sætte roller på
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();