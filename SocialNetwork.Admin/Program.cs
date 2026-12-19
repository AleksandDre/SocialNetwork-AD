
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using SocialNetwork.Admin.Services;

var builder = WebApplication.CreateBuilder(args);

// MVC Controllers and Views
builder.Services.AddControllersWithViews();

// Server-side session ticket store
builder.Services.AddSingleton<ServerSideTicketStore>();

builder.Services.AddSingleton<ITicketStore>(sp =>
    sp.GetRequiredService<ServerSideTicketStore>());

builder.Services.AddSingleton<
    IPostConfigureOptions<CookieAuthenticationOptions>,
    CookieTicketStorePostConfigure>();

// Cookie Authentication
builder.Services.AddAuthentication(
    CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "SocialNetwork.Admin.Session";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;

        options.LoginPath = "/Account/Login";
        options.SlidingExpiration = false;
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    });

// Authorization
builder.Services.AddAuthorization();

// Admin API HttpClient
builder.Services.AddHttpClient<AdminApiClient>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["ApiBaseUrl"] ?? "https://localhost:7041/");

    client.Timeout = TimeSpan.FromSeconds(15);
});

var app = builder.Build();

// HTTP Pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
