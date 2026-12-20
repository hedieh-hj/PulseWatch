using PulseWatch.Infrastructure;
using PulseWatch.Worker;
var builder = Host.CreateApplicationBuilder(args); builder.Services.AddPulseWatchInfrastructure(builder.Configuration); builder.Services.AddHostedService<Worker>(); var host = builder.Build(); host.Run();
