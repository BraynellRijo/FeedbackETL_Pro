using FeedbackETL.Data.Application.Interfaces;
using FeedbackETL.Data.Application.Orchestration;

namespace FeedbackETL.Worker.ExtensionMethods
{
    public static class PipelineRegistration
    {
        public static IServiceCollection AddPipelineComponents(this IServiceCollection services)
        {
            services.AddScoped<IPipelineOrchestrator, PipelineOrchestrator>();
            return services;
        }
    }
}
