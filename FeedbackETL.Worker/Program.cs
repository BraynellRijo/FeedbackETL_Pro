using FeedbackETL.Data.Shared.Models.Feedback;
using FeedbackETL.Worker;
using FeedbackETL.Worker.ExtensionMethods;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<Worker>();

builder.Services.AddOptions<FeedbackOptions>()
    .Bind(builder.Configuration.GetSection(FeedbackOptions.SectionName))
    .Validate(options => !string.IsNullOrWhiteSpace(options.OltpConnectionString), "Falta OltpConnectionString.")
    .Validate(options => !string.IsNullOrWhiteSpace(options.OlapConnectionString), "Falta OlapConnectionString.")
    .Validate(options => options.DimensionBatchSize > 0, "DimensionBatchSize debe ser mayor que cero.")
    .Validate(options => options.FeedbackBatchSize > 0, "FeedbackBatchSize debe ser mayor que cero.")
    .Validate(options => options.DimensionStartYear > 0 && options.DimensionEndYear >= options.DimensionStartYear,
        "El rango de años de DimDate no es válido.")
    .Validate(options =>
    {
        string[] requiredPaths =
        [
            "SourceData", "Customers", "Products",
            "Social_Comments", "Surveys", "Web_Reviews"
        ];
        return options.CSVPaths is not null
            && requiredPaths.All(key => options.CSVPaths.TryGetValue(key, out var path) && !string.IsNullOrWhiteSpace(path));
    }, "Faltan rutas CSV requeridas.")
    .ValidateOnStart();

// Inyecciones de Dependencia Modulares por Tipo
builder.Services.AddInfrastructureHelpers()
    .AddInfrastructureServices()
    .AddPipelineComponents();

var host = builder.Build();
host.Run();
