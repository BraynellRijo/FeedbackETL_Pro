using FeedbackETL.Data.Ingestion.Csv.Contracts;
using FeedbackETL.Data.OperationalStore.Oltp.Contracts;
using FeedbackETL.Data.Warehouse.Olap.Contracts;
using FeedbackETL.Data.Ingestion.Csv.Services;
using FeedbackETL.Data.Warehouse.Olap.Services;
using FeedbackETL.Data.OperationalStore.Oltp.Services;

namespace FeedbackETL.Worker.ExtensionMethods
{
    public static class ServiceRegistration
    {
        public static IServiceCollection AddInfrastructureServices(this IServiceCollection services)
        {
            services.AddTransient<ICatalogSynchronizer, CatalogSynchronizer>();
            services.AddScoped<IOlapCatalogSynchronizer, OlapCatalogSynchronizer>();
            services.AddScoped<IFeedbackDateRangeProvider, FeedbackDateRangeProvider>();
            services.AddSingleton<IDimensionKeyCacheProvider, DimensionKeyCacheProvider>();
            services.AddSingleton<IDimensionKeyResolver, DimensionKeyResolver>();

            return services;
        }
    }
}
