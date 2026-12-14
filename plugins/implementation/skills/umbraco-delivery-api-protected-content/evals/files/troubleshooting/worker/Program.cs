using Acme.PartnerSync;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHttpClient();
builder.Services.AddSingleton<UmbracoTokenCache>();
builder.Services.AddHostedService<PartnerSyncWorker>();

await builder.Build().RunAsync();
