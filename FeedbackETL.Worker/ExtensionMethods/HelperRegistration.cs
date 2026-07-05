using FeedbackETL.Core.Interfaces.Helpers;
using FeedbackETL.Core.Interfaces.Services;
using FeedbackETL.Infrastructure.Helpers;
using FeedbackETL.Infrastructure.Services;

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
