using Microsoft.EntityFrameworkCore;

namespace SCADAHMI_API.Data;

/*
    TODO: This is supposed to be for the SQLite database.
    Command/Event logging will have to be added here eventually. 
*/
public class AppDbContext : DbContext
{
    public DbSet<ApiEvent> ApiEvents => Set<ApiEvent>();
    public DbSet<CommandEvent> CommandEvents => Set<CommandEvent>();
    public DbSet<AudioOutputChannelProfile> AudioOutputChannelProfiles => Set<AudioOutputChannelProfile>();

    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AudioOutputChannelProfile>().HasKey(x => x.Uid);
        modelBuilder.Entity<AudioOutputChannelProfile>().Property(x => x.Uid).HasMaxLength(768);
        base.OnModelCreating(modelBuilder);
    }
}
