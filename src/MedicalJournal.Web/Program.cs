using MedicalJournal.Application.Publishing;
using MedicalJournal.Infrastructure.Persistence;
using MedicalJournal.Web.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews(options => options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddDbContext<JournalDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Journal")));
builder.Services.AddIdentity<IdentityUser, IdentityRole>()
    .AddEntityFrameworkStores<JournalDbContext>();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/account/login";
    options.AccessDeniedPath = "/account/denied";
});
builder.Services.AddScoped<IEditorialStore, EditorialStore>();
builder.Services.AddScoped<IEditorialWorkflow, EditorialWorkflow>();
builder.Services.AddScoped<IPublicationQueries, PublicationQueries>();
builder.Services.AddSingleton(TimeProvider.System);

var app = builder.Build();
if (args.Contains("--initialize"))
{
    await JournalSetup.InitializeAsync(app.Services, app.Configuration);
    return;
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets();
app.MapControllerRoute("areas", "{area:exists}/{controller=Desk}/{action=Index}/{id?}").WithStaticAssets();
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}").WithStaticAssets();
app.Run();
