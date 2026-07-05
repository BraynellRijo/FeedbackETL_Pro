using FeedbackETL.Core.Models.Feedback;
using FeedbackETL.Worker;
using FeedbackETL.Worker.ExtensionMethods;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<Worker>();

builder.Services.Configure<FeedbackOptions>(
    builder.Configuration.GetSection(FeedbackOptions.SectionName));

// Inyecciones de Dependencia Modulares por Tipo
builder.Services.AddInfrastructureHelpers()
    .AddInfrastructureServices()
    .AddPipelineComponents();

var host = builder.Build();
host.Run();
