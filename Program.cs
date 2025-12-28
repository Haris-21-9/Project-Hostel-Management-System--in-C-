using HostelProject.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.CookiePolicy;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddControllersWithViews();

// ? FIX: Add global cookie policy to resolve deprecated feature warning
builder.Services.Configure<CookiePolicyOptions>(options =>
{
    options.MinimumSameSitePolicy = SameSiteMode.Lax;
    options.HttpOnly = HttpOnlyPolicy.Always;
    options.Secure = CookieSecurePolicy.Always; // Requires HTTPS
});

// Add session services
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.Name = "HostelSession";
    options.Cookie.SameSite = SameSiteMode.Lax; // Changed from Strict to Lax for better compatibility
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});

// Register DbContext with SQL Server
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<HostelContext>(options =>
    options.UseSqlServer(connectionString, 
        sqlOptions => 
        {
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 1,
                maxRetryDelay: TimeSpan.FromSeconds(2),
                errorNumbersToAdd: null
            );
            sqlOptions.CommandTimeout(30); // 60 second command timeout
        }));

// Add HttpContextAccessor for accessing session in views
builder.Services.AddHttpContextAccessor();

var app = builder.Build();

// ? FIX: Ensure database exists and apply migrations with improved timeout handling
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<HostelContext>();
        
        Console.WriteLine("Attempting to connect to SQL Server...");
        Console.WriteLine($"Server: DESKTOP-2RGK9IP\\SQLEXPRESS");
        Console.WriteLine($"Database: HostelDB");
        
        // Use a cancellation token with timeout for connection attempts
        using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(60)))
        {
            try
            {
                // Try to connect to the database with timeout
                var canConnect = context.Database.CanConnectAsync(cts.Token).GetAwaiter().GetResult();
                
                if (canConnect)
                {
                    // Database exists, apply pending migrations
                    Console.WriteLine("? Database connection successful. Applying migrations...");
                    context.Database.Migrate();
                    Console.WriteLine("? Migrations applied successfully!");
                }
                else
                {
                    // Database doesn't exist, create it and apply migrations
                    Console.WriteLine("Database does not exist. Creating database and applying migrations...");
                    context.Database.Migrate(); // This will create the database if it doesn't exist
                    Console.WriteLine("? Database created and migrations applied successfully!");
                }
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("================================================");
                Console.WriteLine("CONNECTION TIMEOUT ERROR:");
                Console.WriteLine("================================================");
                Console.WriteLine("Connection attempt timed out after 60 seconds.");
                Console.WriteLine("");
                Console.WriteLine("Possible solutions:");
                Console.WriteLine("1. Check if SQL Server Express is running:");
                Console.WriteLine("   - Open Services (services.msc)");
                Console.WriteLine("   - Look for 'SQL Server (SQLEXPRESS)'");
                Console.WriteLine("   - Ensure it's 'Running'");
                Console.WriteLine("");
                Console.WriteLine("2. Check if SQL Server Browser is running:");
                Console.WriteLine("   - In Services, look for 'SQL Server Browser'");
                Console.WriteLine("   - Start it if it's stopped");
                Console.WriteLine("");
                Console.WriteLine("3. Verify SQL Server is accepting connections:");
                Console.WriteLine("   - Open SQL Server Configuration Manager");
                Console.WriteLine("   - Enable TCP/IP protocol");
                Console.WriteLine("   - Restart SQL Server service");
                Console.WriteLine("");
                Console.WriteLine("4. Check Windows Firewall:");
                Console.WriteLine("   - Allow SQL Server through firewall");
                Console.WriteLine("   - Port 1433 (default) or dynamic port");
                Console.WriteLine("");
                Console.WriteLine("5. Test connection manually:");
                Console.WriteLine("   - Open SQL Server Management Studio");
                Console.WriteLine("   - Try connecting to: DESKTOP-2RGK9IP\\SQLEXPRESS");
                Console.WriteLine("================================================");
            }
        }
    }
    catch (Microsoft.Data.SqlClient.SqlException sqlEx)
    {
        // Handle SQL Server specific errors
        if (sqlEx.Message.Contains("Connection Timeout") || sqlEx.Message.Contains("timeout"))
        {
            Console.WriteLine("================================================");
            Console.WriteLine("SQL SERVER CONNECTION TIMEOUT:");
            Console.WriteLine("================================================");
            Console.WriteLine($"Error: {sqlEx.Message}");
            Console.WriteLine("");
            Console.WriteLine("This usually means:");
            Console.WriteLine("1. SQL Server is not running or not accessible");
            Console.WriteLine("2. SQL Server Browser service is not running");
            Console.WriteLine("3. Firewall is blocking the connection");
            Console.WriteLine("4. Network connectivity issues");
            Console.WriteLine("");
            Console.WriteLine("Quick fixes:");
            Console.WriteLine("- Start SQL Server (SQLEXPRESS) service");
            Console.WriteLine("- Start SQL Server Browser service");
            Console.WriteLine("- Check Windows Firewall settings");
            Console.WriteLine("================================================");
        }
        else if (sqlEx.Message.Contains("Cannot open database") || sqlEx.Message.Contains("Login failed"))
        {
            Console.WriteLine("================================================");
            Console.WriteLine("DATABASE CONNECTION ERROR:");
            Console.WriteLine("================================================");
            Console.WriteLine($"Error: {sqlEx.Message}");
            Console.WriteLine("");
            Console.WriteLine("Possible solutions:");
            Console.WriteLine("1. Ensure SQL Server Express is running");
            Console.WriteLine("2. Check if the database 'HostelDB' exists");
            Console.WriteLine("3. Verify your Windows user has permissions");
            Console.WriteLine("4. Try creating the database manually:");
            Console.WriteLine("   - Open SQL Server Management Studio");
            Console.WriteLine("   - Connect to: DESKTOP-2RGK9IP\\SQLEXPRESS");
            Console.WriteLine("   - Run: CREATE DATABASE HostelDB;");
            Console.WriteLine("5. Or update the connection string in appsettings.json");
            Console.WriteLine("================================================");
        }
        else
        {
            Console.WriteLine($"Database error: {sqlEx.Message}");
            Console.WriteLine($"Error Number: {sqlEx.Number}");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Database initialization error: {ex.Message}");
        Console.WriteLine($"Error Type: {ex.GetType().Name}");
        if (ex.InnerException != null)
        {
            Console.WriteLine($"Inner Exception: {ex.InnerException.Message}");
        }
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// ? FIX: Add cookie policy middleware BEFORE session
app.UseCookiePolicy();

// Session MUST come before Authorization
app.UseSession();

app.UseAuthorization();

// ✅ IMPORTANT: Map API controllers first, then MVC routes
app.MapControllers();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
