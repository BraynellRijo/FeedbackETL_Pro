using FeedbackETL.Data.Application.Contracts;
using FeedbackETL.Data.Application.Orchestration;

namespace FeedbackETL.Worker.ExtensionMethods
{
    public static class PipelineRegistration
    {
        public static IServiceCollection AddPipelineComponents(this IServiceCollection services)
        {
            services.AddScoped<IDimensionLoadOrchestrator, DimensionLoadOrchestrator>();
            return services;
        }
    }
}
