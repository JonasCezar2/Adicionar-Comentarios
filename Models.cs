using Microsoft.EntityFrameworkCore;

namespace FishImpress;

public class Creator
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Handle { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Bio { get; set; } = "";
    public string Style { get; set; } = "";
    public string Location { get; set; } = "";
    public string? AvatarUrl { get; set; } // Foto anterior por URL; mantida para perfis existentes.
    public string? AvatarMimeType { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string PlanCode { get; set; } = "";
    public string SubscriptionStatus { get; set; } = "";
    public string? MercadoPagoSubscriptionId { get; set; }
    public string? PendingPlanCode { get; set; }
    public List<Project> Projects { get; set; } = [];
    public List<ContactMessage> ReceivedMessages { get; set; } = [];
}

public class CreatorAvatar
{
    public int CreatorId { get; set; }
    public Creator Creator { get; set; } = null!;
    public byte[] Data { get; set; } = [];
}

public class Project
{
    public int Id { get; set; }
    public int CreatorId { get; set; }
    public Creator Creator { get; set; } = null!;
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Category { get; set; } = "";
    public string Style { get; set; } = "";
    public string Process { get; set; } = "";
    public string Material { get; set; } = "";

    public string? ImageUrl { get; set; }
    public byte[]? ImageData { get; set; }
    public string? ImageMimeType { get; set; }

    public int PriceCents { get; set; }
    public bool IsArchived { get; set; }
    public int ProductionDays { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<ProjectImage> Images { get; set; } = [];
}

public class ProjectImage
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public Project Project { get; set; } = null!;

    public string Url { get; set; } = "";
    public byte[]? Data { get; set; }
    public string? MimeType { get; set; }
    public int Position { get; set; }


}

public sealed class ProjectModel
{
    public int ProjectId { get; set; }
    public Project Project { get; set; } = null!;
    public byte[] Data { get; set; } = [];
}

public sealed class ProjectDownload //registra quem baixou cada projeto.
{
    public int Id { get; set; }

    public int ProjectId { get; set; }
    public Project Project { get; set; } = null!;

    public int CreatorId { get; set; }
    public Creator Creator { get; set; } = null!;

    public DateTime DownloadedAt { get; set; } = DateTime.UtcNow;
}


public sealed class ProjectComment //armazena os comentários, autores e datas.
{
    public int Id { get; set; }

    public int ProjectId { get; set; }
    public Project Project { get; set; } = null!;

    public int CreatorId { get; set; }
    public Creator Creator { get; set; } = null!;

    public string Content { get; set; } = "";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}













public class ContactMessage
{
    public int Id { get; set; }
    public int CreatorId { get; set; }
    public Creator Creator { get; set; } = null!;
    public int ProjectId { get; set; }
    public Project Project { get; set; } = null!;
    public string SenderName { get; set; } = "";
    public string SenderEmail { get; set; } = "";
    public string Body { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class FishDb(DbContextOptions<FishDb> options) : DbContext(options)
{
    public DbSet<Creator> Creators => Set<Creator>();
    public DbSet<CreatorAvatar> CreatorAvatars => Set<CreatorAvatar>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectImage> ProjectImages => Set<ProjectImage>();
    public DbSet<ProjectModel> ProjectModels => Set<ProjectModel>();
    public DbSet<MarketplaceSeller> MarketplaceSellers => Set<MarketplaceSeller>();
    public DbSet<MarketplaceOrder> MarketplaceOrders => Set<MarketplaceOrder>(); //serão usados para verificar compras aprovadas.
    public DbSet<MarketplacePaymentRecord> MarketplacePayments => Set<MarketplacePaymentRecord>();
    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();

    public DbSet<ProjectDownload> ProjectDownloads => Set<ProjectDownload>(); // Registra o download do projeto
    public DbSet<ProjectComment> ProjectComments => Set<ProjectComment>(); // Armazena os comentários




    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MarketplaceSeller>().HasKey(x => x.CreatorId);
        modelBuilder.Entity<MarketplaceSeller>().HasIndex(x => x.CollectorId).IsUnique();
        modelBuilder.Entity<MarketplaceSeller>().HasOne(x => x.Creator).WithOne().HasForeignKey<MarketplaceSeller>(x => x.CreatorId);
        modelBuilder.Entity<MarketplaceOrder>().HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<MarketplaceOrder>().HasOne(x => x.Buyer).WithMany().HasForeignKey(x => x.BuyerId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<MarketplaceOrder>().HasOne(x => x.Seller).WithMany().HasForeignKey(x => x.SellerId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<MarketplaceOrder>().HasIndex(x => new { x.BuyerId, x.ProjectId, x.CreatedAt });
        modelBuilder.Entity<MarketplacePaymentRecord>().Property(x => x.Id).ValueGeneratedNever();
        modelBuilder.Entity<MarketplacePaymentRecord>().HasOne(x => x.Order).WithMany(x => x.Payments).HasForeignKey(x => x.OrderId);
        modelBuilder.Entity<Creator>().HasIndex(x => x.Email).IsUnique();
        modelBuilder.Entity<Creator>().HasIndex(x => x.Handle).IsUnique();
        modelBuilder.Entity<CreatorAvatar>().HasKey(x => x.CreatorId);
        modelBuilder.Entity<CreatorAvatar>().HasOne(x => x.Creator).WithOne().HasForeignKey<CreatorAvatar>(x => x.CreatorId);
        modelBuilder.Entity<Project>().HasOne(x => x.Creator).WithMany(x => x.Projects).HasForeignKey(x => x.CreatorId);
        modelBuilder.Entity<Project>().HasIndex(x => x.CreatedAt);
        modelBuilder.Entity<Project>().HasIndex(x => x.Category);
        modelBuilder.Entity<Creator>().HasIndex(x => x.MercadoPagoSubscriptionId).IsUnique();
        modelBuilder.Entity<ProjectImage>().HasOne(x => x.Project).WithMany(x => x.Images).HasForeignKey(x => x.ProjectId);
        modelBuilder.Entity<ProjectImage>().HasIndex(x => new { x.ProjectId, x.Position });
        modelBuilder.Entity<ProjectModel>().HasKey(x => x.ProjectId);
        modelBuilder.Entity<ProjectModel>().HasOne(x => x.Project).WithOne().HasForeignKey<ProjectModel>(x => x.ProjectId);
        modelBuilder.Entity<ContactMessage>().HasOne(x => x.Creator).WithMany(x => x.ReceivedMessages).HasForeignKey(x => x.CreatorId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ContactMessage>().HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<ContactMessage>().HasIndex(x => new { x.CreatorId, x.CreatedAt });



// Configuração dos downloads dos projetos
modelBuilder.Entity<ProjectDownload>()
    .HasOne(x => x.Project)
    .WithMany()
    .HasForeignKey(x => x.ProjectId)
    .OnDelete(DeleteBehavior.Cascade);

modelBuilder.Entity<ProjectDownload>()
    .HasOne(x => x.Creator)
    .WithMany()
    .HasForeignKey(x => x.CreatorId)
    .OnDelete(DeleteBehavior.Restrict);

modelBuilder.Entity<ProjectDownload>()
    .HasIndex(x => new { x.CreatorId, x.ProjectId })
    .IsUnique();

//alterado


modelBuilder.Entity<ProjectComment>()
    .HasOne(x => x.Project)
    .WithMany()
    .HasForeignKey(x => x.ProjectId)
    .OnDelete(DeleteBehavior.Cascade);

modelBuilder.Entity<ProjectComment>()
    .HasOne(x => x.Creator)
    .WithMany()
    .HasForeignKey(x => x.CreatorId)
    .OnDelete(DeleteBehavior.Restrict);

modelBuilder.Entity<ProjectComment>()
    .HasIndex(x => new { x.ProjectId, x.CreatedAt });

//alterado







    }
}
