using Acme.PartnerSync;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<PartnerSyncWorker>();

await builder.Build().RunAsync();
