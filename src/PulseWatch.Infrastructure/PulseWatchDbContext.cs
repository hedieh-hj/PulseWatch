using Microsoft.EntityFrameworkCore;
using PulseWatch.Domain;
using PulseWatch.Application;
using DomainMonitor = PulseWatch.Domain.Monitor;

namespace PulseWatch.Infrastructure;

public sealed class PulseWatchDbContext : DbContext
{
    public DbSet<DomainMonitor> Monitors => Set<DomainMonitor>();
    public DbSet<CheckResult> CheckResults => Set<CheckResult>();
    public DbSet<Incident> Incidents => Set<Incident>();
    public PulseWatchDbContext(DbContextOptions<PulseWatchDbContext> options) : base(options) { }
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<DomainMonitor>(e => { e.HasKey(x => x.Id); e.Property(x => x.Url).HasConversion<string>(); e.Property(x => x.ExpectedStatusCodes).HasConversion(v => string.Join(',', v), v => v.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToHashSet()); e.HasIndex(x => new { x.OwnerId, x.IsEnabled, x.NextCheckAtUtc }); e.Property(x => x.Name).HasMaxLength(120).IsRequired(); });
        b.Entity<CheckResult>(e => { e.HasKey(x => x.Id); e.HasIndex(x => new { x.MonitorId, x.CheckedAtUtc }); e.Property(x => x.FailureMessage).HasMaxLength(240); });
        b.Entity<Incident>(e => { e.HasKey(x => x.Id); e.HasIndex(x => new { x.MonitorId, x.Status }); e.Property(x => x.FailureMessage).HasMaxLength(240); });
    }
}

public sealed class EfMonitorStore : IMonitorStore
{
    private readonly IDbContextFactory<PulseWatchDbContext> _factory;
    public EfMonitorStore(IDbContextFactory<PulseWatchDbContext> factory) => _factory = factory;
    public IReadOnlyCollection<DomainMonitor> Monitors { get { using var db = _factory.CreateDbContext(); return db.Monitors.AsNoTracking().ToList(); } }
    public IReadOnlyCollection<CheckResult> Checks { get { using var db = _factory.CreateDbContext(); return db.CheckResults.AsNoTracking().ToList(); } }
    public IReadOnlyCollection<Incident> Incidents { get { using var db = _factory.CreateDbContext(); return db.Incidents.AsNoTracking().ToList(); } }
    public void Add(DomainMonitor monitor) { using var db = _factory.CreateDbContext(); db.Monitors.Add(monitor); db.SaveChanges(); }
    public void Add(CheckResult result) { using var db = _factory.CreateDbContext(); db.CheckResults.Add(result); db.SaveChanges(); }
    public void Add(Incident incident) { using var db = _factory.CreateDbContext(); db.Incidents.Add(incident); db.SaveChanges(); }
    public void Save(DomainMonitor monitor) { using var db = _factory.CreateDbContext(); db.Monitors.Update(monitor); db.SaveChanges(); }
    public void Save(Incident incident) { using var db = _factory.CreateDbContext(); db.Incidents.Update(incident); db.SaveChanges(); }
    public int DeleteChecksOlderThan(DateTime cutoffUtc, int batchSize) { using var db = _factory.CreateDbContext(); var old = db.CheckResults.Where(x => x.CheckedAtUtc < cutoffUtc).OrderBy(x => x.CheckedAtUtc).Take(batchSize).ToList(); db.CheckResults.RemoveRange(old); db.SaveChanges(); return old.Count; }
}
