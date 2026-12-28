using MedicalJournal.Application.Accounts;
using MedicalJournal.Application.Contacts;
using MedicalJournal.Application.Manuscripts;
using MedicalJournal.Application.Publishing.Editorial;
using MedicalJournal.Application.Publishing.Issues;
using MedicalJournal.Application.Publishing.Reading;
using MedicalJournal.Application.Reporting;
using MedicalJournal.Infrastructure.Persistence;
using MedicalJournal.Infrastructure.Persistence.Accounts;
using MedicalJournal.Infrastructure.Persistence.Contacts;
using MedicalJournal.Infrastructure.Persistence.Manuscripts;
using MedicalJournal.Infrastructure.Persistence.Publishing;
using MedicalJournal.Infrastructure.Persistence.Reporting;
using MedicalJournal.Web.BackgroundServices;
using MedicalJournal.Web.Initialization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews(options => options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
var port = builder.Configuration.GetValue("LocalPort", 5045);
builder.WebHost.ConfigureKestrel(options => options.ListenLocalhost(port));
var connection = new SqlConnectionStringBuilder(builder.Configuration.GetConnectionString("Journal"));
var server = connection.DataSource.Split('\\', ',')[0];
if (server is not ("localhost" or "." or "(local)" or "(localdb)" or "127.0.0.1" or "::1"))
    throw new InvalidOperationException("SQL Server must be local.");

builder.Services.AddDbContext<JournalDbContext>(options => options.UseSqlServer(connection.ConnectionString));
builder.Services.AddIdentity<IdentityUser, IdentityRole>()
    .AddEntityFrameworkStores<JournalDbContext>();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/account/login";
    options.AccessDeniedPath = "/account/denied";
});
builder.Services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero);
builder.Services.AddScoped<IAuthorAccounts, AuthorAccounts>();
builder.Services.AddScoped<IManuscriptIntake, ManuscriptIntake>();
builder.Services.AddScoped<IContactInbox, ContactInbox>();
builder.Services.AddScoped<IEditorialStore, EditorialStore>();
builder.Services.AddScoped<IEditorialWorkflow, EditorialWorkflow>();
builder.Services.AddScoped<IEditorialReports, EditorialReports>();
builder.Services.AddScoped<IPublicationQueries, PublicationQueries>();
builder.Services.AddScoped<IPublicationPhotos, PublicationPhotos>();
builder.Services.AddScoped<IIssueFileQueries, IssueFileQueries>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHostedService<ScheduledPublicationWorker>();

var app = builder.Build();
var seedPresentation = args.Contains("--seed-presentation");
if (seedPresentation && !string.Equals(connection.InitialCatalog, PresentationSetup.DatabaseName, StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("Presentation samples require the dedicated presentation database.");

if (args.Contains("--initialize") || seedPresentation)
{
    await JournalSetup.InitializeAsync(app.Services, app.Configuration);
    if (seedPresentation)
        await PresentationSetup.SeedAsync(app.Services, app.Configuration, app.Environment.WebRootPath);
    return;
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");

}

app.Use(async (context, next) =>
{
    if (context.Request.Host.Host is not ("localhost" or "127.0.0.1" or "[::1]" or "::1"))
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        return;
    }

    context.Response.Headers.ContentSecurityPolicy =
        "default-src 'self'; img-src 'self' data:; style-src 'self'; script-src 'self'; " +
        "object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";
    context.Response.Headers.XContentTypeOptions = "nosniff";
    await next(context);
});
// Serve local assets directly before the endpoint-backed static asset mapping.
// This also keeps styles and images available when a precompressed variant is absent.
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets();
app.MapControllerRoute("areas", "{area:exists}/{controller=Desk}/{action=Index}/{id?}").WithStaticAssets();
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}").WithStaticAssets();
app.Run();
