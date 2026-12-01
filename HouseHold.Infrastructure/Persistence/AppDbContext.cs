using HouseHold.Domain.Entities;
using HouseHold.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace HouseHold.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<ClientProfile> ClientProfiles => Set<ClientProfile>();
    public DbSet<ProviderProfile> ProviderProfiles => Set<ProviderProfile>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<ProviderCategory> ProviderCategories => Set<ProviderCategory>();
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<Job> Jobs => Set<Job>();
    public DbSet<JobPhoto> JobPhotos => Set<JobPhoto>();
    public DbSet<Quote> Quotes => Set<Quote>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<Report> Reports => Set<Report>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<AppUser>(e =>
        {
            e.Property(u => u.FullName).HasMaxLength(120);
            e.Property(u => u.CountryCode).HasMaxLength(2);
        });

        b.Entity<ClientProfile>(e =>
        {
            e.HasKey(p => p.UserId);
            e.HasOne<AppUser>().WithOne().HasForeignKey<ClientProfile>(p => p.UserId);
            e.HasOne(p => p.DefaultAddress).WithMany().HasForeignKey(p => p.DefaultAddressId).OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<ProviderProfile>(e =>
        {
            e.HasKey(p => p.UserId);
            e.HasOne<AppUser>().WithOne().HasForeignKey<ProviderProfile>(p => p.UserId);
            e.Property(p => p.Location).HasColumnType("geography");
            e.Property(p => p.AvgRating).HasPrecision(3, 2);
            e.HasMany(p => p.Categories).WithOne().HasForeignKey(pc => pc.ProviderId);
            e.HasIndex(p => p.ApprovalStatus);
        });

        b.Entity<Category>(e =>
        {
            e.Property(c => c.Name).HasMaxLength(80);
            e.Property(c => c.Slug).HasMaxLength(80);
            e.HasIndex(c => c.Slug).IsUnique();
            e.HasOne(c => c.Parent).WithMany().HasForeignKey(c => c.ParentId).OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<ProviderCategory>(e =>
        {
            e.HasKey(pc => new { pc.ProviderId, pc.CategoryId });
            e.HasOne(pc => pc.Category).WithMany().HasForeignKey(pc => pc.CategoryId);
        });

        b.Entity<Address>(e =>
        {
            e.Property(a => a.Location).HasColumnType("geography");
            e.Property(a => a.CountryCode).HasMaxLength(2);
            e.HasOne<AppUser>().WithMany().HasForeignKey(a => a.UserId);
        });

        b.Entity<Job>(e =>
        {
            e.Property(j => j.Title).HasMaxLength(150);
            e.Property(j => j.Currency).HasMaxLength(3);
            e.Property(j => j.BudgetMin).HasPrecision(12, 2);
            e.Property(j => j.BudgetMax).HasPrecision(12, 2);
            e.HasOne<AppUser>().WithMany().HasForeignKey(j => j.ClientId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(j => j.Category).WithMany().HasForeignKey(j => j.CategoryId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(j => j.Address).WithMany().HasForeignKey(j => j.AddressId).OnDelete(DeleteBehavior.NoAction);
            e.HasMany(j => j.Photos).WithOne().HasForeignKey(p => p.JobId);
            e.HasMany(j => j.Quotes).WithOne(q => q.Job).HasForeignKey(q => q.JobId);
            e.HasIndex(j => new { j.Status, j.CategoryId });
            e.HasIndex(j => j.AssignedProviderId);
        });

        b.Entity<Quote>(e =>
        {
            e.Property(q => q.Price).HasPrecision(12, 2);
            e.Property(q => q.Currency).HasMaxLength(3);
            e.HasOne<ProviderProfile>().WithMany().HasForeignKey(q => q.ProviderId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(q => new { q.JobId, q.ProviderId }).IsUnique();
        });

        b.Entity<Conversation>(e =>
        {
            e.HasOne(c => c.Job).WithMany().HasForeignKey(c => c.JobId).OnDelete(DeleteBehavior.NoAction);
            e.HasMany(c => c.Messages).WithOne().HasForeignKey(m => m.ConversationId);
            e.HasIndex(c => new { c.JobId, c.ProviderId }).IsUnique();
        });

        b.Entity<Review>(e =>
        {
            e.HasOne<Job>().WithMany().HasForeignKey(r => r.JobId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<ProviderProfile>().WithMany().HasForeignKey(r => r.ProviderId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(r => r.JobId).IsUnique();
            e.ToTable(t => t.HasCheckConstraint("CK_Reviews_Rating", "[Rating] BETWEEN 1 AND 5"));
        });

        b.Entity<Payment>(e =>
        {
            e.Property(p => p.Amount).HasPrecision(12, 2);
            e.Property(p => p.Commission).HasPrecision(12, 2);
            e.Property(p => p.ProviderShare).HasPrecision(12, 2);
            e.Property(p => p.Currency).HasMaxLength(3);
            e.Property(p => p.GatewayRef).HasMaxLength(200);
            e.Property(p => p.GatewayPaymentId).HasMaxLength(200);
            e.Property(p => p.FailureReason).HasMaxLength(500);
            e.HasOne<AppUser>().WithMany().HasForeignKey(p => p.PayerId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<Job>().WithMany().HasForeignKey(p => p.JobId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<Quote>().WithMany().HasForeignKey(p => p.QuoteId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(p => new { p.Gateway, p.GatewayRef });
            e.HasIndex(p => p.JobId);
        });

        b.Entity<Subscription>(e =>
        {
            e.HasOne<ProviderProfile>().WithMany().HasForeignKey(s => s.ProviderId).OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<Report>(e =>
        {
            e.HasOne<AppUser>().WithMany().HasForeignKey(r => r.ReporterId).OnDelete(DeleteBehavior.NoAction);
            e.Property(r => r.Reason).HasMaxLength(1000);
            e.Property(r => r.AdminNote).HasMaxLength(1000);
            e.HasIndex(r => r.Status);
            e.HasIndex(r => new { r.ReporterId, r.TargetType, r.TargetId });
        });

        b.Entity<Category>().HasData(SeedData.Categories);
    }
}
