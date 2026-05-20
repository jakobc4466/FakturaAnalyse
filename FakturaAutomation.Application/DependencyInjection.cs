using FakturaAutomation.Application.Features.Invoices;
using FakturaAutomation.Application.Features.Upload;
using FakturaAutomation.Application.Features.Users;
using Microsoft.Extensions.DependencyInjection;

// Jakob
namespace FakturaAutomation.Application
{
    /// <summary>
    /// Represents DependencyInjection.
    /// </summary>
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddScoped<AnalyzeInvoicesService>();
            services.AddScoped<AnalyzeSelectedInvoicesService>();
            services.AddScoped<AnalysisSettingsService>();
            services.AddScoped<DeleteInvoiceGroupService>();
            services.AddScoped<GetDashboardInvoicesService>();
            services.AddScoped<InvoiceDetailsService>();
            services.AddScoped<InvoiceEmailImportService>();
            services.AddScoped<InvoiceMatchAnalysisService>();
            services.AddScoped<ReanalyzeAllInvoicesService>();
            services.AddScoped<InvoiceFileService>();
            services.AddScoped<InvoiceUploadService>();
            services.AddScoped<UploadInvoiceHandler>();
            services.AddScoped<UserAccountService>();

            return services;
        }
    }
}
