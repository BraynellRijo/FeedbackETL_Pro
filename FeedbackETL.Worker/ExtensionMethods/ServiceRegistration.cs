using FeedbackETL.Data.Ingestion.Csv.Services;
using FeedbackETL.Data.Warehouse.Olap.Services;
using FeedbackETL.Data.OperationalStore.Oltp.Services;
using FeedbackETL.Data.Shared.Services;
using FeedbackETL.Data.Application.Pipelines;
using FeedbackETL.Data.Ingestion.Csv.Extractors;
using FeedbackETL.Data.Shared.Models.Feedback;
using FeedbackETL.Data.Ingestion.Csv.Interfaces;
using FeedbackETL.Data.Warehouse.Olap.Interfaces;
using FeedbackETL.Data.OperationalStore.Oltp.Interfaces;
using FeedbackETL.Data.Application.Interfaces;
using FeedbackETL.Data.Shared.Interfaces.Services;

namespace FeedbackETL.Worker.ExtensionMethods
{
    public static class ServiceRegistration
    {
        public static IServiceCollection AddInfrastructureServices(this IServiceCollection services)
        {
            services.AddTransient<ICatalogSynchronizer, CatalogSynchronizer>();
            services.AddScoped<IOlapCatalogSynchronizer, OlapCatalogSynchronizer>();
            services.AddScoped<IFeedbackDateRangeProvider, FeedbackDateRangeProvider>();
            services.AddScoped<ILoader, FeedbackLoaderService>();
            services.AddScoped<IMasterDataCacheService, MasterDataCacheService>();
            services.AddScoped<IDataExtractor<RawFeedback>, CSVFeedbacksExtractor>();
            services.AddScoped<IFeedbackPipelineExecutor, FeedbackPipelineExecutor>();

            return services;
        }
    }
}
