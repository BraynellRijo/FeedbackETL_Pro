using FeedbackETL.Data.Shared.Helpers;
using FeedbackETL.Data.Shared.Interfaces.Helpers;
using FeedbackETL.Data.Shared.Interfaces.Services;
using FeedbackETL.Data.Shared.Observability;

namespace FeedbackETL.Worker.ExtensionMethods
{
    public static class HelperRegistration
    {
        public static IServiceCollection AddInfrastructureHelpers(this IServiceCollection services)
        {
            services.AddSingleton<IMetricsCollector, MetricsCollector>();
            services.AddSingleton<ICsvMapperFactory, CsvMapperFactory>();
            services.AddSingleton<ICSVReaderHelper, CSVReaderHelper>();
            services.AddSingleton<IIdNormalizationHelper, IdNormalizationHelper>();

            return services;
        }
    }
}
