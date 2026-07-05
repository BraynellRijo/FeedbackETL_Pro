using FeedbackETL.Application.Interfaces;
using FeedbackETL.Application.UseCases;
using FeedbackETL.Core.Interfaces.Services;
using FeedbackETL.Core.Interfaces.Services.Extractors;
using FeedbackETL.Core.Interfaces.Services.Loaders;
using FeedbackETL.Core.Models.Feedback;
using FeedbackETL.Infrastructure.Features.Feedbacks.Services;
using FeedbackETL.Infrastructure.Features.Feedbacks.Services.Extractors;
using FeedbackETL.Infrastructure.Features.Feedbacks.Services.Loaders;

namespace FeedbackETL.Worker.ExtensionMethods
{
    public static class ServiceRegistration
    {
        public static IServiceCollection AddInfrastructureServices(this IServiceCollection services)
        {
            services.AddTransient<ICatalogSynchronizer, CatalogSynchronizer>();
            services.AddScoped<IFeedbackLoader, FeedbackLoaderService>();
            services.AddScoped<IMasterDataCacheService, MasterDataCacheService>();
            services.AddScoped<IDataExtractor<RawFeedback>, CSVFeedbacksExtractor>();

            return services;
        }
    }
}
