using FitCast.Api.Data;
using FitCast.Api.DTOs;
using FitCast.Api.Extensions;
using FitCast.Api.Jobs;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Quartz;
using Quartz.Listener;
using System.Globalization;
using System.Net;
using System.Net.Mail;
using System.Text;

namespace FitCast.Api
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            var cultureInfo = new CultureInfo("en-GB");
            CultureInfo.DefaultThreadCurrentCulture = cultureInfo;
            CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;

            builder.WebHost.UseKestrel(options => options.AddServerHeader = false);

            builder.Services.AddApplicationServices(builder.Configuration, builder.Environment);

            builder.Services.AddAccountRateLimiting(builder.Environment);

            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowSelectiveOrigins", b =>
                {
                    b.WithOrigins(
                        "http://localhost:4200",
                        "https://localhost:4200",
                        "https://fitcast.uk",
                        "https://www.fitcast.uk"
                        )
                    .AllowAnyMethod()
                    .AllowAnyHeader()
                    .AllowCredentials();
                });
            });
            
            var emailHost = builder.Configuration["Email:Host"];
            var emailPort = builder.Configuration.GetValue<int>("Email:Port");
            var emailUsername = builder.Configuration["Email:Username"];
            var emailPassword = builder.Configuration["Email:Password"];

            var emailBuilder = builder.Services
                .AddFluentEmail(builder.Configuration["Email:SenderEmail"], builder.Configuration["Email:Sender"]);

            if (string.IsNullOrWhiteSpace(emailUsername))
            {
                emailBuilder.AddSmtpSender(emailHost, emailPort);
            }
            else
            {
                emailBuilder.AddSmtpSender(() => new SmtpClient(emailHost, emailPort)
                {
                    EnableSsl = true,
                    Credentials = new NetworkCredential(emailUsername, emailPassword)
                });
            }

            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGenAuth();

            if (!string.IsNullOrWhiteSpace(builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"]))
            {
                builder.Services.AddApplicationInsightsTelemetry();
            }

            builder.Services.AddAuthorization();

            builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(o =>
                {
                    o.RequireHttpsMetadata = false;
                    o.TokenValidationParameters = new TokenValidationParameters
                    {
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt_Secret"]!)),
                        ValidIssuer = builder.Configuration["Jwt_Issuer"],
                        ValidAudience = builder.Configuration["Jwt_Audience"],
                        ClockSkew = TimeSpan.Zero
                    };

                    o.Events = new JwtBearerEvents
                    {
                        OnAuthenticationFailed = ctx =>
                        {
                            var logger = ctx.HttpContext.RequestServices.GetRequiredService<ILogger<Program>>();
                            logger.LogWarning("JWT authentication failed: {Message}", ctx.Exception.Message);
                            return Task.CompletedTask;
                        }
                    };
                });

            builder.Services.AddControllers()
                .ConfigureApiBehaviorOptions(options =>
                {
                    options.InvalidModelStateResponseFactory = context =>
                    {
                        // all validation error messages through data annotations
                        var errors = context.ModelState
                            .Where(e => e.Value?.Errors.Count > 0)
                            .SelectMany(e => e.Value!.Errors)
                            .Select(e => e.ErrorMessage)
                            .ToList();

                        // if at some point we want to create a combined messages
                        // string. join all the errors through a bullet point or ';' for instance

                        // custom api response
                        var apiResponse = new ApiResponseDto<string>
                        {
                            Data = null,
                            Message = errors.FirstOrDefault() ?? "Validation Failed",
                            Success = false
                        };

                        return new BadRequestObjectResult(apiResponse);
                    };
                });

          
            // Job keys are declared here (rather than inline inside AddQuartz) so the same
            // JobKey instances can be reused below to wire up the JobChainingJobListener once
            // the scheduler exists. Chain order: SessionSync -> InvalidTokenCleanup ->
            // InvisiblePaymentCleanup -> DeletedClientCleanup -> ClientDataGathering -> TrainerRevenueGathering ->
            // ExpiredNotificationStatusChange -> BookingMaterialization
            var sessionSyncJobKey = new JobKey("DailySessionSyncJob");
            var invalidTokenCleanupJobKey = new JobKey("DailyInvalidTokenCleanup");
            var invisiblePaymentCleanupJobKey = new JobKey("DailyInvisiblePaymentCleanup");
            var deletedClientCleanupJobKey = new JobKey("DailyDeletedClientCleanup");
            var clientDataJobKey = new JobKey("DailyClientDataGathering");
            var trainerRevenueJobKey = new JobKey("DailyTrainerRevenueGathering");
            var expiredNotificationStatusJobKey = new JobKey("DailyExpiredNotificationStatusChangeJob");
            var bookingMaterializationJobKey = new JobKey("DailyMaterializationJob");

            builder.Services.AddQuartz(q =>
            {
                var timezone = TimeZoneInfo.Utc;

                // registering job for DI container
                q.AddJob<DailySessionSyncJob>(opts => opts.WithIdentity(sessionSyncJobKey));

                // only the first job in the chain has a cron trigger - every job after it
                // is started by the JobChainingJobListener once the previous one finishes
                q.AddTrigger(opts => opts
                .ForJob(sessionSyncJobKey)
                .WithIdentity("DailySessionSyncJob-trigger")
                .WithCronSchedule("0 0 0 * * ?", x => x
                .InTimeZone(timezone)
                .WithMisfireHandlingInstructionFireAndProceed())
                .WithDescription("Runs daily at midnight - 12:00AM to begin all background jobs")
                );


                // chain-triggered by DailySessionSyncJob completing - no trigger of its own.
                // StoreDurably() is required here: Quartz normally drops triggerless jobs as
                // orphaned, so a job that's only ever started via TriggerJob (as the chain
                // listener does) has to opt out of that by declaring itself durable.
                q.AddJob<DailyInvalidTokenCleanup>(opts => opts.WithIdentity(invalidTokenCleanupJobKey).StoreDurably());

                q.AddJob<DailyInvisiblePaymentCleanup>(opts => opts.WithIdentity(invisiblePaymentCleanupJobKey).StoreDurably());

                q.AddJob<DailyDeletedClientCleanup>(opts => opts.WithIdentity(deletedClientCleanupJobKey).StoreDurably());

                q.AddJob<DailyClientDataGathering>(opts => opts.WithIdentity(clientDataJobKey).StoreDurably());

                q.AddJob<DailyTrainerRevenueGathering>(opts => opts.WithIdentity(trainerRevenueJobKey).StoreDurably());

                q.AddJob<DailyExpiredNotificationStatusChangeJob>(opts => opts.WithIdentity(expiredNotificationStatusJobKey).StoreDurably());

                q.AddJob<DailyMaterializationJob>(opts => opts.WithIdentity(bookingMaterializationJobKey).StoreDurably());
            });

            builder.Services.AddQuartzHostedService(q => q.WaitForJobsToComplete = true);

            var app = builder.Build();

            // allows for http redirection from old / default to custom domain
            app.Use(async (context, next) =>
            {
                var host = context.Request.Host.Host;

                // Redirect from Azure default domain to custom domain
                if (host.EndsWith("azurewebsites.net", StringComparison.OrdinalIgnoreCase))
                {
                    var newUrl = $"https://fitcast.uk{context.Request.Path}{context.Request.QueryString}";
                    context.Response.Redirect(newUrl, permanent: true);
                    return;
                }

                await next();
            });

            app.MapGet("/google45f9e3f493489c5e.html",
                () => Results.Content("google-site-verification: google45f9e3f493489c5e.html", "text/plain"));

            using (var scope = app.Services.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<DataContext>();

                if (app.Environment.IsEnvironment("Testing"))
                {
                    await context.Database.EnsureCreatedAsync();
                }
                else
                {
                    var hasMigrations = context.Database.GetMigrations().Any();
                    if (hasMigrations)
                    {
                        await context.Database.MigrateAsync(); // applies pending, creates DB if needed
                    }
                    else
                    {
                        await context.Database.EnsureCreatedAsync(); // bootstrap database schema when no migrations exist
                    }
                }
            }

            // Skipped entirely in the Testing environment: CustomWebApplicationFactory already
            // strips the Quartz hosted service so background jobs never run during integration
            // tests, but ISchedulerFactory.GetScheduler() below fully constructs a real scheduler
            // (thread pool included) regardless of that - bypassing the hosted-service removal
            // entirely. Left unguarded, every WebApplicationFactory instance in the test run spins
            // up its own live scheduler bound to that host's ILoggerFactory; when the host is later
            // disposed, the scheduler's background thread pool can still be running and throws
            // ObjectDisposedException on 'LoggerFactory' the next time it logs. Timing-dependent,
            // so it surfaces on whichever test happens to be running at the time - and more often
            // under CI's different scheduling/load than locally.
            if (!app.Environment.IsEnvironment("Testing"))
            {
                using var scope = app.Services.CreateScope();
                var schedulerFactory = scope.ServiceProvider.GetRequiredService<ISchedulerFactory>();
                var scheduler = await schedulerFactory.GetScheduler();

                // registered globally: it only acts on jobs that have an explicit chain link below,
                // so it's safe even if more (unrelated) jobs are added to the scheduler later.
                // Chaining fires the next job regardless of whether the previous one succeeded or
                // threw - these five jobs are independent cleanup/gathering processes, not a
                // fail-fast pipeline, so that's the desired behaviour here, not an oversight.
                var dailyJobChainListener = new JobChainingJobListener("DailyJobChain");
                dailyJobChainListener.AddJobChainLink(sessionSyncJobKey, invalidTokenCleanupJobKey);
                dailyJobChainListener.AddJobChainLink(invalidTokenCleanupJobKey, invisiblePaymentCleanupJobKey);
                dailyJobChainListener.AddJobChainLink(invisiblePaymentCleanupJobKey, deletedClientCleanupJobKey);
                dailyJobChainListener.AddJobChainLink(deletedClientCleanupJobKey, clientDataJobKey);
                dailyJobChainListener.AddJobChainLink(clientDataJobKey, trainerRevenueJobKey);
                dailyJobChainListener.AddJobChainLink(trainerRevenueJobKey, expiredNotificationStatusJobKey);
                dailyJobChainListener.AddJobChainLink(expiredNotificationStatusJobKey, bookingMaterializationJobKey);

                scheduler.ListenerManager.AddJobListener(dailyJobChainListener);
            }

            // captures the bool set to EnableSwagger on azure
            // allowing or disallowing swagger in production
            var enableSwagger = app.Environment.IsDevelopment() ||
                builder.Configuration.GetValue<bool>("EnableSwagger");

            if (enableSwagger)
            {
                app.UseSwagger();
                app.UseSwaggerUI(c =>
                {
                    c.SwaggerEndpoint("/swagger/v1/swagger.json", "FitCast API v1");
                    c.RoutePrefix = app.Environment.IsDevelopment() ? string.Empty : "swagger";
                });
            }

            // Enable serving static files from wwwroot with cache control
            app.UseStaticFiles(new StaticFileOptions
            {
                OnPrepareResponse = ctx =>
                {
                    // Cache static assets (JS, CSS) for 1 year since they have hashes
                    if (ctx.File.Name.EndsWith(".js") || ctx.File.Name.EndsWith(".css"))
                    {
                        ctx.Context.Response.Headers.Append("Cache-Control", "public,max-age=31536000,immutable");
                    }
                    // Don't cache index.html
                    else if (ctx.File.Name == "index.html")
                    {
                        ctx.Context.Response.Headers.Append("Cache-Control", "no-cache,no-store,must-revalidate");
                        ctx.Context.Response.Headers.Append("Pragma", "no-cache");
                        ctx.Context.Response.Headers.Append("Expires", "0");
                    }
                }
            });
            app.UseHttpsRedirection();
            app.UseCors("AllowSelectiveOrigins");

            app.UseRateLimiter();

            app.UseExceptionHandler();

            // Authentication should come before Authorization
            // both should run before .MapControllers
            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllers();

            // Fallback to Angular SPA ONLY for non-API routes
            // This prevents /api/* routes from being caught by the SPA fallback
            app.MapFallback(context =>
            {
                // Don't intercept API calls
                if (context.Request.Path.StartsWithSegments("/api"))
                {
                    context.Response.StatusCode = 404;
                    return Task.CompletedTask;
                }

                // Serve Angular index.html for all other routes
                context.Response.ContentType = "text/html";
                return context.Response.SendFileAsync("wwwroot/index.html");
            });
            app.Run();
        }
    }
}





