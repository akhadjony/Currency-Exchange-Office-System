using CoreWCF;
using CoreWCF.Channels;
using CoreWCF.Configuration;
using CoreWCF.Description;
using CurrencyExchange.Contracts.ServiceContracts;
using CurrencyExchange.Service.Data;
using CurrencyExchange.Service.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---- Configuration -----------------------------------------------------
builder.Services.Configure<NbpOptions>(builder.Configuration.GetSection("Nbp"));
builder.Services.Configure<ExchangeOfficeOptions>(builder.Configuration.GetSection("ExchangeOffice"));

var enableHttp = builder.Configuration.GetValue("Wcf:EnableHttp", true);
var enableHttps = builder.Configuration.GetValue("Wcf:EnableHttps", true);

// ---- Database (SQLite via EF Core) -------------------------------------
var connStr = builder.Configuration.GetConnectionString("Sqlite") ?? "Data Source=currency-exchange.db";
builder.Services.AddDbContext<AppDbContext>(opt => opt.UseSqlite(connStr));

// ---- HTTP client for NBP API ------------------------------------------
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient<NbpApiClient>();

// ---- CoreWCF services -------------------------------------------------
builder.Services.AddServiceModelServices();
builder.Services.AddServiceModelMetadata();
builder.Services.AddSingleton<IServiceBehavior, UseRequestHeadersForMetadataAddressBehavior>();

builder.Services.AddScoped<HelloService>();
builder.Services.AddScoped<CurrencyRatesService>();
builder.Services.AddScoped<ExchangeOfficeService>();

var app = builder.Build();

// ---- Apply schema on startup ------------------------------------------
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

// ---- Map WCF endpoints ------------------------------------------------
// HTTP uses BasicHttpBinding (plain SOAP) for legacy interoperability and the
// local lab demo. HTTPS uses BasicHttpsBinding so credentials and session
// tokens travel over TLS.
app.UseServiceModel(b =>
{
    b.AddService<HelloService>(o => o.DebugBehavior.IncludeExceptionDetailInFaults = true);
    b.AddService<CurrencyRatesService>(o => o.DebugBehavior.IncludeExceptionDetailInFaults = true);
    b.AddService<ExchangeOfficeService>(o => o.DebugBehavior.IncludeExceptionDetailInFaults = true);

    if (enableHttp)
    {
        var basic = new BasicHttpBinding();
        b.AddServiceEndpoint<HelloService, IHelloService>(basic, "/HelloService.svc");
        b.AddServiceEndpoint<CurrencyRatesService, ICurrencyRatesService>(basic, "/CurrencyRatesService.svc");
        b.AddServiceEndpoint<ExchangeOfficeService, IExchangeOfficeService>(basic, "/ExchangeOfficeService.svc");
    }

    if (enableHttps)
    {
        var secure = new BasicHttpBinding(BasicHttpSecurityMode.Transport);
        b.AddServiceEndpoint<HelloService, IHelloService>(secure, "/HelloService.svc");
        b.AddServiceEndpoint<CurrencyRatesService, ICurrencyRatesService>(secure, "/CurrencyRatesService.svc");
        b.AddServiceEndpoint<ExchangeOfficeService, IExchangeOfficeService>(secure, "/ExchangeOfficeService.svc");
    }

    b.ConfigureServiceHostBase<HelloService>(EnableMetadata);
    b.ConfigureServiceHostBase<CurrencyRatesService>(EnableMetadata);
    b.ConfigureServiceHostBase<ExchangeOfficeService>(EnableMetadata);
});

// Friendly landing page when a developer opens the root URL in a browser.
app.MapGet("/", (HttpContext ctx) =>
{
    var origin = $"{ctx.Request.Scheme}://{ctx.Request.Host}";
    var lines = new List<string>
    {
        "Currency Exchange Office - WCF Service",
        "",
        "Endpoints (BasicHttpBinding / BasicHttpsBinding, SOAP 1.1):",
        $"  {origin}/HelloService.svc            (Lab 1)",
        $"  {origin}/CurrencyRatesService.svc    (Labs 2-4, 13)",
        $"  {origin}/ExchangeOfficeService.svc   (Labs 5-14)",
        "",
        "Append ?wsdl to any endpoint for the WSDL document.",
        "HTTPS is recommended for any non-local deployment so that",
        "credentials and session tokens travel encrypted.",
    };
    return Results.Text(string.Join('\n', lines) + '\n', "text/plain");
});

app.Run();

static void EnableMetadata(ServiceHostBase host)
{
    var smb = host.Description.Behaviors.Find<ServiceMetadataBehavior>();
    if (smb is null)
    {
        smb = new ServiceMetadataBehavior { HttpGetEnabled = true, HttpsGetEnabled = true };
        host.Description.Behaviors.Add(smb);
    }
    else
    {
        smb.HttpGetEnabled = true;
        smb.HttpsGetEnabled = true;
    }
}
