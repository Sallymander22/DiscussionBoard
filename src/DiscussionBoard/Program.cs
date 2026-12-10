using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using DiscussionBoard.Data;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using Serilog;
using Serilog.Formatting.Compact;
using DiscussionBoard.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;

namespace DiscussionBoard
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Get the location of the Logs folder for SeriLog
            var logPath = Path.Combine(builder.Environment.ContentRootPath, "Logs", "discussionboard-.json");
            builder.Configuration["Serilog:WriteTo:1:Args:configure:0:Args:path"] = logPath;

            builder.Services.AddSerilog((services, configuration) =>
                configuration.ReadFrom.Configuration(builder.Configuration)
            );

            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ??
                                   throw new InvalidOperationException(
                                       "Connection string 'DefaultConnection' not found.");

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlite(connectionString));

            builder.Services.AddDatabaseDeveloperPageExceptionFilter();

            builder.Services.AddScoped<ForumService>();
            builder.Services.AddScoped<DiscussionThreadService>();
            builder.Services.AddScoped<PostService>();
            builder.Services.AddScoped<IUserProfileService, UserProfileService>();
            builder.Services.AddScoped<UserProfileService>();
            builder.Services.AddScoped<IUserProfileService, UserProfileService>();
            builder.Services.AddScoped<UserProfileService>();
            //pls ignore that it's registered 4 times I struggled w this so bad

            builder.Services.AddScoped<IApplicationAuthorizationService, ApplicationAuthorizationService>();

            builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
                    options.SignIn.RequireConfirmedAccount = !builder.Environment.IsDevelopment())
                .AddRoles<IdentityRole>().AddEntityFrameworkStores<ApplicationDbContext>();

            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy(
                    ApplicationAuthorizationPolicies.IsOwnerOrAdmin,
                    policy =>
                        policy.Requirements.Add(
                            new IsOwnerOrAdminRequirement()));
            });

            builder.Services.AddScoped<IAuthorizationHandler,
                IsOwnerOrAdminHandler>();

            builder.Services.AddRazorPages(options =>
            {
                options.Conventions.AuthorizeFolder("/Forums");
                options.Conventions.AuthorizeFolder("/Discussions");
                options.Conventions.AuthorizePage("/MyProfile");
            });

            builder.Services.AddSingleton<ILogReader, JsonLogReader>();

            builder.Services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                options.KnownNetworks.Clear();
                options.KnownProxies.Clear();
                options.KnownIPNetworks.Add(new System.Net.IPNetwork(System.Net.IPAddress.Parse("172.16.0.0"), 12));
            });

            builder.Services.AddScoped<IPrivateMessageService, PrivateMessageService>();

            var keysPath = Path.Combine(builder.Environment.ContentRootPath, "Data", "keys");
            Directory.CreateDirectory(keysPath);
            builder.Services.AddDataProtection()
                .PersistKeysToFileSystem(new DirectoryInfo(keysPath))
                .SetApplicationName("DiscussionBoard");

            var app = builder.Build();

            Directory.CreateDirectory(Path.Combine(app.Environment.ContentRootPath, "Data"));

            if (!app.Environment.IsDevelopment())
            {
                using (var scope = app.Services.CreateScope())
                {
                    try
                    {
                        Directory.CreateDirectory(Path.Combine(app.Environment.ContentRootPath, "Data"));
                        var db = scope.ServiceProvider
                            .GetRequiredService<ApplicationDbContext>();
                        db.Database.Migrate();
                        app.Logger.LogInformation("Database migrations applied");
                    }
                    catch (Exception ex)
                    {
                        app.Logger.LogCritical(ex, "Database migration failed");
                        throw;
                    }

                    try
                    {
                        var roles = scope.ServiceProvider
                            .GetRequiredService<RoleManager<IdentityRole>>();
                        if (!roles.RoleExistsAsync(ApplicationRoles.Admin)
                                .GetAwaiter().GetResult())
                        {
                            var result = roles.CreateAsync(
                                    new IdentityRole(ApplicationRoles.Admin))
                                .GetAwaiter().GetResult();
                            if (!result.Succeeded)
                                throw new InvalidOperationException(
                                    "Unable to create Admin role");
                        }
                    }
                    catch (Exception ex)
                    {
                        app.Logger.LogCritical(ex, "Role initialization failed");
                        throw;
                    }

                    try
                    {
                        var email = app.Configuration["AdminAccount:Email"];
                        var password = app.Configuration["AdminAccount:Password"];
                        if (email is not null || password is not null)
                        {
                            if (string.IsNullOrWhiteSpace(email) ||
                                string.IsNullOrWhiteSpace(password) ||
                                !new System.ComponentModel.DataAnnotations
                                    .EmailAddressAttribute().IsValid(email))
                                throw new InvalidOperationException(
                                    "Invalid administrator configuration");
                            var users = scope.ServiceProvider
                                .GetRequiredService<UserManager<ApplicationUser>>();
                            var admin = users.FindByEmailAsync(email)
                                .GetAwaiter().GetResult();
                            if (admin is null)
                            {
                                admin = new ApplicationUser
                                {
                                    UserName = email,
                                    Email = email,
                                    EmailConfirmed = true
                                };
                                var created = users.CreateAsync(admin, password)
                                    .GetAwaiter().GetResult();
                                if (!created.Succeeded)
                                    throw new InvalidOperationException(
                                        "Administrator creation failed");
                                var assigned = users.AddToRoleAsync(admin,
                                    ApplicationRoles.Admin).GetAwaiter().GetResult();
                                if (!assigned.Succeeded)
                                {
                                    var removed = users.DeleteAsync(admin)
                                        .GetAwaiter().GetResult();
                                    if (!removed.Succeeded)
                                        throw new InvalidOperationException(
                                            "Administrator cleanup failed; seek help");
                                    throw new InvalidOperationException(
                                        "Administrator role assignment failed");
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        app.Logger.LogCritical(ex, "Administrator seeding failed");
                        throw;
                    }
                }
            }

            app.UseForwardedHeaders();

                // Configure the HTTP request pipeline.
                if (app.Environment.IsDevelopment())
                {
                    app.UseMigrationsEndPoint();
                }
                else
                {
                    app.UseExceptionHandler("/Error");
                    // The default HSTS value is 30 days.
                    // You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                    app.UseHsts();
                }

                if (app.Environment.IsDevelopment())
                {
                    app.UseHttpsRedirection();
                }

                app.Use(async (context, next) =>
                {
                    context.Response.Headers.Append("Content-Security-Policy",
                        "default-src 'self'; " +
                        "script-src 'self'; " +
                        "style-src 'self'; " +
                        "img-src 'self' data: https:; " +
                        "font-src 'self'; " +
                        "base-uri 'self'; " +
                        "form-action 'self'; " +
                        "frame-ancestors 'none';");

                    await next();
                });

                app.UseRouting();

                app.UseAuthentication();
                app.UseAuthorization();

                app.MapStaticAssets();

                app.MapRazorPages()
                    .WithStaticAssets();

                app.Run();
            }
        }
    }
