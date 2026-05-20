using FakturaAutomation.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


// Umut
namespace FakturaAutomation.Infrastructure.Persistence
{
    /// <summary>
    /// Represents AppDbContext.
    /// </summary>
    public class AppDbContext: DbContext
    {
        public DbSet<InvoiceEntity> Invoices { get; set; }
        public DbSet<UserEntity> Users { get; set; }
        public DbSet<AuditEntryEntity> AuditEntries { get; set; }
        public DbSet<AnalysisSettingsEntity> AnalysisSettings { get; set; }

        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {

        }

    }
}
