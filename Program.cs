using ClaudeCodeGuide.Services;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddSingleton<IArticleRepository, FileArticleRepository>();
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/cd-admin/login";
        options.AccessDeniedPath = "/cd-admin/login";
        options.Cookie.Name = "claude-code-guide-admin";
    });
builder.Services.AddAuthorization();

var app = builder.Build();

app.Services.GetRequiredService<IArticleRepository>();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "admin",
    pattern: "cd-admin/{action=Entry}/{id?}",
    defaults: new { controller = "Admin" });

app.MapControllerRoute(
    name: "article",
    pattern: "{slug}",
    defaults: new { controller = "Articles", action = "Details" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
