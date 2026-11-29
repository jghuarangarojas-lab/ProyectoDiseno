using Irrigation.Application.Interfaces.Repositories;
using Irrigation.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Irrigation.Infrastructure.Persistence.Repositories;

public sealed class PumpConfigRepository : IPumpConfigRepository
{
    private readonly IrrigationDbContext _dbContext;

    public PumpConfigRepository(IrrigationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ConfiguracionBomba> GetOrCreateAsync(CancellationToken cancellationToken = default)
    {
        var config = await _dbContext.ConfiguracionesBomba
            .FirstOrDefaultAsync(entity => entity.Id == ConfiguracionBomba.DefaultId, cancellationToken);

        if (config is null)
        {
            config = ConfiguracionBomba.CreateDefault();
            await _dbContext.ConfiguracionesBomba.AddAsync(config, cancellationToken);
        }

        return config;
    }

    public async Task<ConfiguracionBomba> GetLockedOrCreateAsync(CancellationToken cancellationToken = default)
    {
        // Npgsql EF 8 no expone ForUpdate() como extensión LINQ; se aplica el
        // bloqueo con SQL parametrizado dentro de la transacción del llamador.
        var config = await _dbContext.ConfiguracionesBomba
            .FromSqlInterpolated($"SELECT * FROM irrigation.pump_config WHERE id = {ConfiguracionBomba.DefaultId} FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);

        if (config is null)
        {
            config = ConfiguracionBomba.CreateDefault();
            await _dbContext.ConfiguracionesBomba.AddAsync(config, cancellationToken);
        }

        return config;
    }
}
