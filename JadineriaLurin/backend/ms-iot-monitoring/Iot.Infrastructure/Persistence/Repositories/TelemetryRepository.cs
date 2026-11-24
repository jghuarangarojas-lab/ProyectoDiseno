using Iot.Application.Interfaces.Repositories;
using Iot.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Iot.Infrastructure.Persistence.Repositories;

public sealed class TelemetryRepository : ITelemetryRepository
{
    private readonly IotDbContext _dbContext;

    public TelemetryRepository(IotDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task AddAsync(TelemetryRecord record, CancellationToken cancellationToken = default)
    {
        _dbContext.TelemetryRecords.Add(record);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<TelemetryRecord>> GetLastAsync(
        string deviceCode,
        int count,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.TelemetryRecords
            .Where(record => record.DeviceCode == deviceCode)
            .OrderByDescending(record => record.RecordedAtUtc)
            .Take(count)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TelemetryRecord>> GetBySectorAsync(
        Guid sectorId,
        DateTime? desde,
        DateTime? hasta,
        int limit,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.TelemetryRecords
            .Where(record => record.SectorId == sectorId)
            .Where(record => desde == null || record.RecordedAtUtc >= desde.Value)
            .Where(record => hasta == null || record.RecordedAtUtc <= hasta.Value)
            .OrderByDescending(record => record.RecordedAtUtc)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TelemetryRecord>> GetRecentAsync(
        int limit,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.TelemetryRecords
            .OrderByDescending(record => record.RecordedAtUtc)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
