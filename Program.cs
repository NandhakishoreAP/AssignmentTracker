using AssignmentTracker.Data;
using AssignmentTracker.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddAuthorization();
builder.Services.AddHttpContextAccessor();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.Configure<AssignmentTracker.Models.AdminAuthOptions>(builder.Configuration.GetSection("AdminAuth"));

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultSignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = CookieAuthenticationDefaults.AuthenticationScheme;
})
.AddCookie(options =>
{
    options.LoginPath = "/Auth/Login";
    options.AccessDeniedPath = "/Auth/AccessDenied";
    options.Cookie.Name = "AssignmentTracker.Auth";
    options.SlidingExpiration = true;
});

var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];

if (!string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret))
{
    builder.Services.AddAuthentication()
        .AddGoogle(options =>
        {
            options.ClientId = googleClientId;
            options.ClientSecret = googleClientSecret;
            options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            options.CallbackPath = "/signin-google";
            options.Events.OnCreatingTicket = context =>
            {
                var selectedRoleValue = context.Properties.Items.TryGetValue("PortalRole", out var roleValue)
                    ? roleValue
                    : LoginRole.User.ToString();
                var selectedRole = Enum.TryParse<LoginRole>(selectedRoleValue, ignoreCase: true, out var parsedRole)
                    ? parsedRole
                    : LoginRole.User;
                var email = context.Principal?.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value
                    ?? context.Principal?.FindFirst("email")?.Value;
                var displayName = context.Principal?.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value
                    ?? context.Principal?.FindFirst("name")?.Value
                    ?? email;
                var providerKey = context.Principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                    ?? context.Principal?.FindFirst("sub")?.Value
                    ?? email;

                if (context.Identity is not null)
                {
                    context.Identity.AddClaim(new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Role, selectedRole.ToString()));

                    if (!string.IsNullOrWhiteSpace(email) && context.Identity.FindFirst(System.Security.Claims.ClaimTypes.Email) is null)
                    {
                        context.Identity.AddClaim(new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Email, email));
                    }

                    if (!string.IsNullOrWhiteSpace(displayName) && context.Identity.FindFirst(System.Security.Claims.ClaimTypes.Name) is null)
                    {
                        context.Identity.AddClaim(new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Name, displayName));
                    }

                    if (!string.IsNullOrWhiteSpace(providerKey) && context.Identity.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier) is null)
                    {
                        context.Identity.AddClaim(new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.NameIdentifier, providerKey));
                    }

                }

                return Task.CompletedTask;
            };
            options.Events.OnRemoteFailure = context =>
            {
                context.Response.Redirect("/Auth/Login?error=google");
                context.HandleResponse();
                return Task.CompletedTask;
            };
        });
}

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    dbContext.Database.EnsureCreated();
    EnsureAssignmentAssigneeColumn(dbContext);
    EnsureAssignmentSubmissionsTable(dbContext);
    EnsureAssignmentSubmissionRoleColumn(dbContext);
    dbContext.Database.ExecuteSqlRaw("UPDATE \"Assignments\" SET \"MentorName\" = 'Priya Sharma' WHERE \"MentorName\" LIKE '%Nandh%';");
    dbContext.Database.ExecuteSqlRaw("UPDATE \"Assignments\" SET \"InternName\" = 'Demo User', \"AssignedToEmail\" = 'demo.user@local' WHERE \"InternName\" LIKE '%Nandh%' OR (\"InternName\" = 'Demo User' AND (\"AssignedToEmail\" IS NULL OR \"AssignedToEmail\" = ''));");
    dbContext.Database.ExecuteSqlRaw("""
        CREATE TABLE IF NOT EXISTS "PortalUsers" (
            "Id" INTEGER NOT NULL CONSTRAINT "PK_PortalUsers" PRIMARY KEY AUTOINCREMENT,
            "Provider" TEXT NOT NULL,
            "ProviderKey" TEXT NOT NULL,
            "Email" TEXT NULL,
            "DisplayName" TEXT NOT NULL,
            "PhotoUrl" TEXT NULL,
            "Role" TEXT NOT NULL,
            "CreatedAtUtc" TEXT NOT NULL,
            "LastLoginAtUtc" TEXT NOT NULL
        );
        """);
    dbContext.Database.ExecuteSqlRaw("""
        CREATE UNIQUE INDEX IF NOT EXISTS "IX_PortalUsers_Provider_ProviderKey"
        ON "PortalUsers" ("Provider", "ProviderKey");
        """);
    DbSeeder.Seed(dbContext);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}


app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// Serve static files from wwwroot (default)
app.UseStaticFiles();
// Serve static files from wwwroot/submissions for uploaded files
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(
        Path.Combine(app.Environment.WebRootPath, "submissions")
    ),
    RequestPath = "/submissions"
});

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

static void EnsureAssignmentAssigneeColumn(AppDbContext dbContext)
{
    var connection = dbContext.Database.GetDbConnection();
    var shouldCloseConnection = connection.State != System.Data.ConnectionState.Open;

    if (shouldCloseConnection)
    {
        connection.Open();
    }

    try
    {
        var columnExists = false;
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "PRAGMA table_info(\"Assignments\");";
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                var columnName = reader["name"]?.ToString();
                if (string.Equals(columnName, "AssignedToEmail", StringComparison.OrdinalIgnoreCase))
                {
                    columnExists = true;
                    break;
                }
            }
        }

        if (!columnExists)
        {
            dbContext.Database.ExecuteSqlRaw("ALTER TABLE \"Assignments\" ADD COLUMN \"AssignedToEmail\" TEXT NULL;");
        }
    }
    finally
    {
        if (shouldCloseConnection)
        {
            connection.Close();
        }
    }
}

static void EnsureAssignmentSubmissionsTable(AppDbContext dbContext)
{
    var connection = dbContext.Database.GetDbConnection();
    var shouldCloseConnection = connection.State != System.Data.ConnectionState.Open;

    if (shouldCloseConnection)
    {
        connection.Open();
    }

    try
    {
        var tableExists = false;
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' AND name = 'AssignmentSubmissions';";
            using var reader = command.ExecuteReader();
            tableExists = reader.Read();
        }

        if (!tableExists)
        {
            dbContext.Database.ExecuteSqlRaw("""
                CREATE TABLE "AssignmentSubmissions" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_AssignmentSubmissions" PRIMARY KEY AUTOINCREMENT,
                    "AssignmentId" INTEGER NOT NULL,
                    "SubmittedByEmail" TEXT NOT NULL,
                    "SubmittedByName" TEXT NOT NULL,
                    "SubmissionUrl" TEXT NULL,
                    "FilePath" TEXT NULL,
                    "OriginalFileName" TEXT NULL,
                    "Notes" TEXT NULL,
                    "SubmittedAtUtc" TEXT NOT NULL,
                    CONSTRAINT "FK_AssignmentSubmissions_Assignments_AssignmentId"
                        FOREIGN KEY ("AssignmentId") REFERENCES "Assignments" ("Id") ON DELETE CASCADE
                );
                """);

            dbContext.Database.ExecuteSqlRaw("""
                CREATE INDEX IF NOT EXISTS "IX_AssignmentSubmissions_AssignmentId"
                ON "AssignmentSubmissions" ("AssignmentId");
                """);
        }
    }
    finally
    {
        if (shouldCloseConnection)
        {
            connection.Close();
        }
    }
}

static void EnsureAssignmentSubmissionRoleColumn(AppDbContext dbContext)
{
    var connection = dbContext.Database.GetDbConnection();
    var shouldCloseConnection = connection.State != System.Data.ConnectionState.Open;

    if (shouldCloseConnection)
    {
        connection.Open();
    }

    try
    {
        var columnExists = false;
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "PRAGMA table_info(\"AssignmentSubmissions\");";
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                var columnName = reader["name"]?.ToString();
                if (string.Equals(columnName, "SubmittedByRole", StringComparison.OrdinalIgnoreCase))
                {
                    columnExists = true;
                    break;
                }
            }
        }

        if (!columnExists)
        {
            dbContext.Database.ExecuteSqlRaw("ALTER TABLE \"AssignmentSubmissions\" ADD COLUMN \"SubmittedByRole\" TEXT NOT NULL DEFAULT 'User';");
        }
    }
    finally
    {
        if (shouldCloseConnection)
        {
            connection.Close();
        }
    }
}
