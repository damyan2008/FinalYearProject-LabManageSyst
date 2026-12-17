using System.Text.Json.Serialization;
using Diplomna.API.BackgroundServices;
using Diplomna.API.Json;
using Diplomna.Data.Common;
using Diplomna.Data;
using Diplomna.Data.Models;
using Diplomna.Core.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

namespace Diplomna.API
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Database
            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(connectionString));
            builder.Services.AddDatabaseDeveloperPageExceptionFilter();

            // Identity with cookie authentication
            builder.Services
                .AddIdentity<ApplicationUser, IdentityRole>(options =>
                {
                    options.SignIn.RequireConfirmedAccount = false;
                    options.User.RequireUniqueEmail = true;
                    options.Password.RequiredLength = DataConstants.PasswordMinLength;

                    // Same key length the original Identity schema migration used.
                    options.Stores.MaxLengthForKeys = 128;
                })
                .AddEntityFrameworkStores<ApplicationDbContext>()
                .AddDefaultTokenProviders();

            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.Cookie.Name = "LabManage.Auth";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.ExpireTimeSpan = TimeSpan.FromDays(7);
                options.SlidingExpiration = true;

                // This is an API: answer with status codes instead of redirecting to a login page.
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

            // Application services
            builder.Services.AddScoped<IAuthService, AuthService>();
            builder.Services.AddScoped<IAccountService, AccountService>();
            builder.Services.AddScoped<ILabService, LabService>();
            builder.Services.AddScoped<IUserService, UserService>();
            builder.Services.AddScoped<INotificationService, NotificationService>();
            builder.Services.AddScoped<IInvitationService, InvitationService>();
            builder.Services.AddScoped<ISectorService, SectorService>();
            builder.Services.AddScoped<IItemService, ItemService>();
            builder.Services.AddScoped<IShoppingListService, ShoppingListService>();
            builder.Services.AddScoped<IPurchaseService, PurchaseService>();
            builder.Services.AddScoped<IAutoBuyService, AutoBuyService>();

            // Runs due autobuy settings once a minute.
            builder.Services.AddHostedService<AutoBuyScheduler>();

            // Uploaded images live outside wwwroot (the client build empties wwwroot).
            // Default: Diplomna.API/uploads. Can be changed with "Uploads:Path" in appsettings.
            var uploadsPath = Path.GetFullPath(
                builder.Configuration["Uploads:Path"] ?? Path.Combine(builder.Environment.ContentRootPath, "uploads"));
            builder.Services.AddSingleton<IImageStorageService>(new ImageStorageService(uploadsPath));

            // Enums travel as text in JSON ("Owner" instead of 2); dates go out as UTC ("...Z").
            builder.Services.AddControllers()
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
                    options.JsonSerializerOptions.Converters.Add(new UtcDateTimeConverter());
                });
            builder.Services.AddProblemDetails();

            var app = builder.Build();

            if (app.Environment.IsDevelopment())
            {
                app.UseMigrationsEndPoint();
            }
            else
            {
                app.UseExceptionHandler();
                app.UseHsts();

                // In development the Vite dev server proxies /api over plain http,
                // so the https redirect is only enabled outside development.
                app.UseHttpsRedirection();
            }

            // Serves the built React app (client `npm run build` outputs to wwwroot).
            app.UseDefaultFiles();
            app.UseStaticFiles();

            // Uploaded item images: /uploads/{file}
            app.UseStaticFiles(new StaticFileOptions
            {
                FileProvider = new PhysicalFileProvider(uploadsPath),
                RequestPath = ImageStorageService.PublicPath,
                OnPrepareResponse = context =>
                    context.Context.Response.Headers.XContentTypeOptions = "nosniff"
            });

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllers();

            // Unknown /api routes are real 404s; every other route goes to the React app.
            app.Map("api/{**rest}", () => Results.NotFound());
            app.MapFallbackToFile("index.html");

            app.Run();
        }
    }
}
