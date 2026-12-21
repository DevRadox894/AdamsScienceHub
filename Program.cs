using AdamsScienceHub.Data;
using AdamsScienceHub.Models;
using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

var builder = WebApplication.CreateBuilder(args);

// MVC
builder.Services.AddControllersWithViews();

// Session
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(1);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Database (SQLite for Development, PostgreSQL for Production)
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

    builder.Services.AddDbContext<DataProtectionKeyContext>(options =>
        options.UseSqlite(builder.Configuration.GetConnectionString("DataProtectionKeyContext")));

}
else
{
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"))
            .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning)));

    builder.Services.AddDbContext<DataProtectionKeyContext>(options =>
     options.UseNpgsql(builder.Configuration.GetConnectionString("DataProtectionKeyContext"))
            .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning))
 );
}
    // Persist Data Protection keys in PostgreSQL
    builder.Services.AddDataProtection()
    .SetApplicationName("AdamsScienceHub")
    .PersistKeysToDbContext<DataProtectionKeyContext>();

// Cookie Authentication
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.ExpireTimeSpan = TimeSpan.FromDays(30);
        options.SlidingExpiration = true;
    });

// Cloudinary
var cloudinarySection = builder.Configuration.GetSection("Cloudinary");
var account = new Account(
    cloudinarySection["CloudName"],
    cloudinarySection["ApiKey"],
    cloudinarySection["ApiSecret"]
);
var cloudinary = new Cloudinary(account) { Api = { Secure = true } };
builder.Services.AddSingleton(cloudinary);

var app = builder.Build();

// Middleware
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

// Routes
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Bind Render PORT safely
var port = Environment.GetEnvironmentVariable("PORT") ?? "5000";
app.Urls.Clear();
app.Urls.Add($"http://0.0.0.0:{port}");

// Run migrations only in Development
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var keyDb = scope.ServiceProvider.GetRequiredService<DataProtectionKeyContext>();

    db.Database.Migrate();
    DbSeeder.EnsureJambStarterBanks(db);
    keyDb.Database.Migrate();

    DbSeeder.SeedAdmin(db);
}
else
{
    // Apply application migrations at startup so new student-profile fields are available on Render.
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var keyDb = scope.ServiceProvider.GetRequiredService<DataProtectionKeyContext>();

    // Older Render databases were created before EF migration history was enabled.
    // Baseline those existing tables so EF does not try to recreate Subjects, Users, etc.
    var connection = db.Database.GetDbConnection();
    await connection.OpenAsync();
    await using (var command = connection.CreateCommand())
    {
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
                "MigrationId" character varying(150) NOT NULL,
                "ProductVersion" character varying(32) NOT NULL,
                CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
            );

            INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
            SELECT migration."MigrationId", migration."ProductVersion"
            FROM (VALUES
                ('20251212184235_InitialPostgresMigration', '10.0.0'),
                ('20251213100541_FixSubjectIdentity', '10.0.0'),
                ('20251219155715_CloudinaryIntegration', '10.0.0'),
                ('20260228013639_InitialCreate', '10.0.0')
            ) AS migration("MigrationId", "ProductVersion")
            WHERE EXISTS (
                SELECT 1 FROM information_schema.tables
                WHERE table_schema = 'public' AND table_name = 'Subjects'
            )
            ON CONFLICT ("MigrationId") DO NOTHING;

            DO $$
            BEGIN
                IF EXISTS (
                    SELECT 1 FROM information_schema.tables
                    WHERE table_schema = 'public' AND table_name = 'Users'
                ) THEN
                    ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "AcademicLevel" text NULL;
                    ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "AcademicProfileCompleted" boolean NOT NULL DEFAULT FALSE;
                    ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "InstitutionName" text NULL;
                    ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "InstitutionType" text NULL;
                    ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "IntendedCourse" text NULL;

                    IF (
                        SELECT data_type FROM information_schema.columns
                        WHERE table_schema = 'public'
                          AND table_name = 'Users'
                          AND column_name = 'AcademicProfileCompleted'
                    ) <> 'boolean' THEN
                        -- Legacy SQLite-style PostgreSQL columns can retain a numeric
                        -- default (0), which PostgreSQL cannot cast automatically.
                        ALTER TABLE "Users"
                        ALTER COLUMN "AcademicProfileCompleted" DROP DEFAULT;
                        ALTER TABLE "Users"
                        ALTER COLUMN "AcademicProfileCompleted" TYPE boolean
                        USING ("AcademicProfileCompleted" <> 0);
                        ALTER TABLE "Users"
                        ALTER COLUMN "AcademicProfileCompleted" SET DEFAULT FALSE;
                    END IF;

                    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
                    VALUES ('20261220230125_AcademicProfileAndJambFlow', '10.0.0')
                    ON CONFLICT ("MigrationId") DO NOTHING;
                END IF;
            END $$;
            """;
        await command.ExecuteNonQueryAsync();
    }

    db.Database.Migrate();

    // Data-protection keys are also stored in the shared PostgreSQL database.
    DbSeeder.EnsureJambStarterBanks(db);

    // Data-protection keys are also stored in the shared PostgreSQL database.
    // Baseline older deployments that already have this table, then apply any
    // missing key-table migrations so anti-forgery tokens can be generated.
    var keyConnection = keyDb.Database.GetDbConnection();
    await keyConnection.OpenAsync();
    await using (var keyCommand = keyConnection.CreateCommand())
    {
        keyCommand.CommandText = """
            CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
                "MigrationId" character varying(150) NOT NULL,
                "ProductVersion" character varying(32) NOT NULL,
                CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
            );

            INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
            SELECT migration."MigrationId", migration."ProductVersion"
            FROM (VALUES
                ('20251216003813_InitialDataProtectionMigration', '10.0.0'),
                ('20260130015350_InitialDataProtection', '10.0.0'),
                ('20260225101057_FixPendingKeys', '10.0.0')
            ) AS migration("MigrationId", "ProductVersion")
            WHERE EXISTS (
                SELECT 1 FROM information_schema.tables
                WHERE table_schema = 'public' AND table_name = 'DataProtectionKeys'
            )
            ON CONFLICT ("MigrationId") DO NOTHING;
            """;
        await keyCommand.ExecuteNonQueryAsync();
    }

    keyDb.Database.Migrate();
    Console.WriteLine("Production application migrations applied.");
}

// Disable inotify watchers in production

app.Run();
