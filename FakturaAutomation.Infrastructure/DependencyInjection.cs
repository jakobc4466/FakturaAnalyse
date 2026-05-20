using FakturaAutomation.Application.Contracts;
using FakturaAutomation.Infrastructure.Email;
using FakturaAutomation.Infrastructure.Pdf;
using FakturaAutomation.Infrastructure.Persistence;
using FakturaAutomation.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FakturaAutomation.Infrastructure
{
    /// <summary>
    /// Represents DependencyInjection.
    /// </summary>
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection s, IConfiguration cfg)
        {
            // --- Database Context (EF Core) ---
            // Configure the SQL Server connection used by the infrastructure layer
            // so repositories can share a single scoped DbContext instance.
            s.AddDbContext<AppDbContext>(opt =>
                opt.UseSqlServer(cfg.GetConnectionString("DefaultConnection")));

            // --- Repositories ---
            // Register data access implementations behind their interfaces to
            // keep application services persistence-agnostic.
            s.AddScoped<IInvoiceRepository, InvoiceRepository>();
            s.AddScoped<IAnalysisSettingsRepository, AnalysisSettingsRepository>();
            s.AddScoped<IUserRepository, UserRepository>();


            // --- Audit Logging ---
            // Capture user/system actions for traceability and compliance.
            s.AddScoped<IAuditService, AuditService>();

            // Persist uploaded invoice files on disk and read mail attachments
            // through Microsoft Graph.
            s.AddScoped<IInvoiceFileStorage, FileSystemInvoiceFileStorage>();
            s.AddScoped<IInvoiceMailReader, GraphMailReaderService>();


            // --- PDF to PNG conversion (for Vision) ---
            // Convert PDFs to images so the vision model can process page content.
            s.AddScoped<IPdfRasterizer, DocnetRasterizer>();


            // --- OpenAI Vision extraction ---
            // Use HttpClientFactory so the extraction service gets resiliency
            // features (timeouts, handler reuse) out of the box.
            s.AddHttpClient<IInvoiceExtractionService, OpenAiInvoiceExtractionService>();

            return s;
        }
    }
}
