using api;
using starter_code;
using starter_code.Data;
using starter_code.Infrastructure.DependencyInjection;
using starter_code.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();
builder.Services.AddControllers().AddJsonOptions(o =>
{
    o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
});

builder.Services.AddApiV2Infrastructure(builder.Configuration);

if (builder.Configuration.GetValue("UseLegacyApi", false))
{
    builder.RegisterApi(Initialiser.GetDir(builder.Configuration.GetValue<string>("DbFile") ?? ""));
}

var app = builder.Build();

Initialiser.Start();
DbInitializer.Seed(app.Services, app.Configuration);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

if (app.Configuration.GetValue("UseLegacyApi", false))
{
    app.UseApi();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseRedirectRoot();
app.MapControllers();
app.MapRazorPages();

app.Run();
