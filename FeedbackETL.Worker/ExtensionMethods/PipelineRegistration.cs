using FeedbackETL.Application.Interfaces;
using FeedbackETL.Application.UseCases;
using FeedbackETL.Infrastructure.Pipelines;

namespace FeedbackETL.Worker.ExtensionMethods
{
    public static class PipelineRegistration
    {
        public static IServiceCollection AddPipelineComponents(this IServiceCollection services)
        {
            services.AddScoped<IFeedbackPipelineExecutor, FeedbackPipelineExecutor>();

            // Orquestador
            services.AddScoped<IFeedbackETLOrchestrator, FeedbackETLOrchestrator>();
            return services;
        }
    }
}
