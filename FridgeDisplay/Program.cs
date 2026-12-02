using FridgeAid.Api.Data;
using FridgeDisplay.Repositories;
using Microsoft.EntityFrameworkCore;
using FridgeDisplay.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens; 

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
var signingKey = builder.Configuration["DeviceJwt:SigningKey"]
    ?? throw new InvalidOperationException("DeviceJwt:SigningKey mangler.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = "FridgeDisplay",
            ValidateAudience = true,
            ValidAudience = "FridgeDisplay.Measurements",
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Convert.FromBase64String(signingKey)),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ValidateLifetime = true
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("MeasurementDevice", policy =>
        policy.RequireAuthenticatedUser().RequireClaim("sub", "fridge-pi-01"));
}); builder.Services.AddAuthentication();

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

//builder.Services.AddScoped<IAdminRepo, AdminRepoDB>();  //login til admin 

var app = builder.Build();

// ----------Opretter admin-brugeren én gang, hvis den ikke findes i databasen----------
//using (IServiceScope scope = app.Services.CreateScope())
//{
//    FridgeAidDbContext context = scope.ServiceProvider.GetRequiredService<FridgeAidDbContext>();

//    if (!context.Admins.Any())
//    {
//        string? adminPassword = builder.Configuration["AdminPassword"];

//        if (!string.IsNullOrEmpty(adminPassword))
//        {
//            Admin admin = new Admin { UserName = "admin" };
//            PasswordHasher<Admin> hasher = new PasswordHasher<Admin>();
//            admin.PasswordHash = hasher.HashPassword(admin, adminPassword);

//            context.Admins.Add(admin);
//            context.SaveChanges();
//        }
//    }
//}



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