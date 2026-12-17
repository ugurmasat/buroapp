using BuroApp.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;


namespace BuroApp.Data;

public class BuroDbContext : DbContext
{
    public BuroDbContext(DbContextOptions<BuroDbContext> options) : base(options) { }

    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<CaseFile> Cases => Set<CaseFile>();
    public DbSet<FeeAgreement> FeeAgreements => Set<FeeAgreement>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Installment> Installments => Set<Installment>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<CaseEvent> CaseEvents => Set<CaseEvent>();
    public DbSet<CaseDocument> CaseDocuments => Set<CaseDocument>();
    public DbSet<CaseFileLink> CaseFileLinks => Set<CaseFileLink>();




    protected override void OnModelCreating(ModelBuilder b)
    {
        // Eşzamanlı düzenleme kontrolü: tüm tablolarda Version = xmin
        foreach (var entity in b.Model.GetEntityTypes()
                     .Where(t => typeof(BaseEntity).IsAssignableFrom(t.ClrType)))
        {
            b.Entity(entity.ClrType).Property(nameof(BaseEntity.Version)).IsRowVersion();
        }

        b.Entity<AppUser>(e =>
        {
            e.HasIndex(x => x.Username).IsUnique();
            e.Property(x => x.Username).HasMaxLength(50).IsRequired();
            e.Property(x => x.FullName).HasMaxLength(150).IsRequired();
            e.Property(x => x.Role).HasConversion<string>().HasMaxLength(30);
        });

        b.Entity<Client>(e =>
        {
            e.Property(x => x.FullName).HasMaxLength(200).IsRequired();
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.FullName);
        });

        b.Entity<CaseFile>(e =>
        {
            e.HasIndex(x => x.FileNo).IsUnique();
            e.Property(x => x.FileNo).HasMaxLength(30).IsRequired();
            e.Property(x => x.Title).HasMaxLength(250).IsRequired();
            e.Property(x => x.CaseType).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.HasOne(x => x.Client).WithMany(c => c.Cases)
                .HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ResponsibleLawyer).WithMany()
                .HasForeignKey(x => x.ResponsibleLawyerId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<FeeAgreement>(e =>
{
    e.Property(x => x.FeeType).HasConversion<string>().HasMaxLength(20);
    e.Property(x => x.FixedAmount).HasColumnType("decimal(18,2)");
    e.Property(x => x.PercentageRate).HasColumnType("decimal(9,4)");
    e.Property(x => x.CaseValue).HasColumnType("decimal(18,2)");
    e.Property(x => x.VatRate).HasColumnType("decimal(5,2)");
    e.Ignore(x => x.CalculatedTotal);
    e.Ignore(x => x.TotalWithVat);
    e.HasOne(x => x.CaseFile).WithMany()
        .HasForeignKey(x => x.CaseFileId).OnDelete(DeleteBehavior.Restrict);
});

        b.Entity<Installment>(e =>
        {
            e.Property(x => x.Amount).HasColumnType("decimal(18,2)");
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.HasOne(x => x.FeeAgreement).WithMany(f => f.Installments)
                .HasForeignKey(x => x.FeeAgreementId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Payment>(e =>
        {
            e.Property(x => x.Amount).HasColumnType("decimal(18,2)");
            e.Property(x => x.Method).HasConversion<string>().HasMaxLength(20);
            e.HasOne(x => x.Installment).WithMany(i => i.Payments)
                .HasForeignKey(x => x.InstallmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.RecordedByUser).WithMany()
                .HasForeignKey(x => x.RecordedByUserId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<Expense>(e =>
        {
            e.Property(x => x.Amount).HasColumnType("decimal(18,2)");
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
            e.HasOne(x => x.CaseFile).WithMany()
                .HasForeignKey(x => x.CaseFileId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.RecordedByUser).WithMany()
                .HasForeignKey(x => x.RecordedByUserId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<CaseEvent>(e =>
{
    e.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
    e.Property(x => x.Title).HasMaxLength(250).IsRequired();
    e.HasOne(x => x.CaseFile).WithMany()
        .HasForeignKey(x => x.CaseFileId).OnDelete(DeleteBehavior.Cascade);
    e.HasOne(x => x.CreatedByUser).WithMany()
        .HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
});
        b.Entity<CaseDocument>(e =>
        {
            e.Property(x => x.FileName).HasMaxLength(255).IsRequired();
            e.Property(x => x.StoredPath).HasMaxLength(500).IsRequired();
            e.HasOne(x => x.CaseFile).WithMany()
                .HasForeignKey(x => x.CaseFileId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.UploadedByUser).WithMany()
                .HasForeignKey(x => x.UploadedByUserId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<CaseFileLink>(e =>
{
    e.Property(x => x.Note).HasMaxLength(500);
    e.HasOne(x => x.CaseFile).WithMany()
        .HasForeignKey(x => x.CaseFileId).OnDelete(DeleteBehavior.Restrict);
    e.HasOne(x => x.LinkedCaseFile).WithMany()
        .HasForeignKey(x => x.LinkedCaseFileId).OnDelete(DeleteBehavior.Restrict);
    e.HasIndex(x => new { x.CaseFileId, x.LinkedCaseFileId }).IsUnique();
});
    }
}

// Sadece "dotnet ef" komutları için
public class BuroDbContextFactory : IDesignTimeDbContextFactory<BuroDbContext>
{
    public BuroDbContext CreateDbContext(string[] args)
    {
        var cs = Environment.GetEnvironmentVariable("BURO_DB")
                 ?? throw new InvalidOperationException("BURO_DB ortam değişkeni bulunamadı.");
        var options = new DbContextOptionsBuilder<BuroDbContext>().UseSqlServer(cs).Options;
        return new BuroDbContext(options);
    }
}