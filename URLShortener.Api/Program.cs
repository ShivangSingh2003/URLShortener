
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using URLShortener.Api.OptionsSetup;
using URLShortener.Application;
using URLShortener.Application.Interfaces;
using URLShortener.Application.Services;
using URLShortener.Infrastructure;
using URLShortener.Infrastructure.Persistence.Context;
using URLShortener.Infrastructure.Persistence.Repositories;

namespace URLShortener.Api
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.

            builder.Services.AddControllers();
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("DevelopmentCorsPolicy", policy =>
                {
                    policy.AllowAnyOrigin()
                        .AllowAnyHeader()
                        .AllowAnyMethod();
                });
            });
            // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
            builder.Services.AddOpenApi();

            var workerIdRaw = builder.Configuration["WORKER_ID"] ?? throw new InvalidOperationException("WORKER_ID is not set.");
            if (!int.TryParse(workerIdRaw, out var workerId))
                throw new InvalidOperationException($"WORKER_ID '{workerIdRaw}' is not a number.");
            //epoch time is set to 2026-12-19T00:00:00Z. 
            var epoch = new DateTimeOffset(2026, 12, 19, 0, 0, 0, TimeSpan.Zero);

            builder.Services.AddOptions<ClickEventWorkerOptions>()
                            .Bind(builder.Configuration.GetSection(ClickEventWorkerOptions.SectionName))
                            .ValidateDataAnnotations()
                            .ValidateOnStart();

            builder.Services.AddHostedService<ClickEventWorker>();

            builder.Services.AddSingleton<IIdGenerator>(new SnowflakeIdGenerator(workerId, epoch));
            builder.Services.AddSingleton<ITokenGenerator, JwtTokenGenerator>();
            builder.Services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
            builder.Services.AddSingleton<IClickEventQueue, ChannelClickEventQueue>();
            
            builder.Services.AddHostedService<ClickEventWorker>();

            builder.Services.AddScoped<IUrlService, UrlService>();
            builder.Services.AddScoped<IUrlRepository, UrlRepository>();
            builder.Services.AddScoped<IUserRepository, UserRepository>();
            builder.Services.AddScoped<IAuthService, AuthService>();

            // Configure Base Address
            builder.Services.Configure<ShortUrlOptions>(builder.Configuration.GetSection("ShortUrl"));
            builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                            .AddJwtBearer();
            builder.Services.AddOptions<JwtOptions>()
                            .Bind(builder.Configuration.GetSection("Jwt"))
                            .ValidateDataAnnotations()
                            .ValidateOnStart();
            builder.Services.ConfigureOptions<JwtBearerOptionsSetup>();

            builder.Services.AddDbContext<AppDbContext>(options =>
            {
                var connectionString = builder.Configuration.GetConnectionString("postgres");
                options.UseNpgsql(connectionString);
            });


            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
                app.MapScalarApiReference();

            }

            app.UseHttpsRedirection();

            app.UseCors("DevelopmentCorsPolicy");


            app.UseAuthentication();
            app.UseAuthorization();


            app.MapControllers();

            app.Run();
        }
    }
}
