using Microsoft.EntityFrameworkCore;

namespace Garmin.Cli.Storage;

/// <summary>
/// SQLite credential store (D009): a single-row <see cref="CredentialRow"/> (Id=1) holding the
/// AES-GCM encrypted secret blob and the recorded key provider, plus an optional single-row
/// <see cref="KeyCleanupRow"/> (Id=1) recording pending key-deletion intent from logout.
/// </summary>
internal sealed class LocalDatabase : DbContext
{
    public LocalDatabase(DbContextOptions<LocalDatabase> options)
        : base(options)
    {
    }

    public DbSet<CredentialRow> Credentials => Set<CredentialRow>();

    public DbSet<KeyCleanupRow> KeyCleanups => Set<KeyCleanupRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CredentialRow>(entity =>
        {
            entity.ToTable("Credentials");
            entity.Property(row => row.EncryptedSecrets).IsRequired();
        });

        modelBuilder.Entity<KeyCleanupRow>(entity =>
        {
            entity.ToTable("KeyCleanups");
        });
    }
}

/// <summary>
/// Credentials table row (single row, Id=1): the encrypted secret blob plus the key provider
/// recorded at login. There is no refresh flag (D003) and no recovery pointer (D004).
/// </summary>
internal sealed class CredentialRow
{
    public int Id { get; set; }

    public byte[] EncryptedSecrets { get; set; } = Array.Empty<byte>();

    public int KeyProvider { get; set; }
}

/// <summary>
/// KeyCleanups table row (optional single row, Id=1): pending key-deletion intent so a failed
/// logout key deletion stays retryable (D009).
/// </summary>
internal sealed class KeyCleanupRow
{
    public int Id { get; set; }

    public int KeyProvider { get; set; }
}
