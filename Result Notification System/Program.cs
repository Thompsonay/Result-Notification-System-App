using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Result_Notification_System;
using Result_Notification_System.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/AdminLogin";
        options.AccessDeniedPath = "/AdminLogin";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/");
    options.Conventions.AllowAnonymousToPage("/AdminLogin");
    options.Conventions.AllowAnonymousToPage("/AdminRegister");
    options.Conventions.AllowAnonymousToPage("/AdminSetup");
    options.Conventions.AllowAnonymousToPage("/Index");
    options.Conventions.AllowAnonymousToPage("/HodLogin");
    options.Conventions.AllowAnonymousToPage("/HodRegister");
    options.Conventions.AllowAnonymousToPage("/SenateLogin");
    options.Conventions.AllowAnonymousToPage("/SenateRegister");
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")
                        ?? "Server=(localdb)\\mssqllocaldb;Database=ScholasticDb;Trusted_Connection=True;MultipleActiveResultSets=true"));

builder.Services.AddScoped<IPasswordHasher<AdminUser>, PasswordHasher<AdminUser>>();
builder.Services.AddScoped<IPasswordHasher<HodUser>, PasswordHasher<HodUser>>();
builder.Services.AddScoped<IPasswordHasher<SenateUser>, PasswordHasher<SenateUser>>();

builder.Services.Configure<SmtpSettings>(builder.Configuration.GetSection("Email"));
builder.Services.Configure<TermiiSettings>(builder.Configuration.GetSection("Termii"));

builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddHttpClient<IWhatsAppService, WhatsAppService>();
builder.Services.AddScoped<INotificationService, NotificationService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    try
    {
        db.Database.Migrate();
    }
    catch (Exception ex)
    {
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        logger.LogWarning(ex, "An error occurred while migrating or initializing the database.");
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();
app.Run();
