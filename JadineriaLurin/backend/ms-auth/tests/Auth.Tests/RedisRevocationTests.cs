using System;
using System.Threading;
using System.Threading.Tasks;
using Auth.Infrastructure.Services;
using LurinSmart.Persistence;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace Auth.Tests;

public class RedisRevocationTests
{
    [Fact]
    public void RevocationCache_MarkRevoked_PublicaEnRedisCompartido()
    {
        var store = new FakeRedisRevocationStore();
        var cache = new RevocationCache(store);
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(15);

        cache.MarkRevoked("jti-123", expiresAt);

        Assert.True(cache.IsRevoked("jti-123"));
        Assert.Equal("jti-123", store.MarkedJti);
        Assert.Equal(expiresAt, store.MarkedExpiration);
    }

    [Fact]
    public async Task TokenRevocationValidator_ConJtiRevocadoEnRedis_NoConsultaAuth()
    {
        var store = new FakeRedisRevocationStore { RevokedJti = "jti-456" };
        var httpFactory = new Mock<System.Net.Http.IHttpClientFactory>();
        var validator = new TokenRevocationValidator(
            httpFactory.Object,
            Options.Create(new PlatformSecurityOptions { FailClosed = true }),
            NullLogger<TokenRevocationValidator>.Instance,
            store);

        var result = await validator.ValidateAsync("jti-456", "user-1");

        Assert.True(result.IsRevoked);
        httpFactory.Verify(
            factory => factory.CreateClient(It.IsAny<string>()),
            Times.Never);
    }

    private sealed class FakeRedisRevocationStore : IRedisRevocationStore
    {
        public bool IsEnabled => true;
        public string? RevokedJti { get; set; }
        public string? MarkedJti { get; private set; }
        public DateTimeOffset MarkedExpiration { get; private set; }

        public Task<bool> IsRevokedAsync(string jti, CancellationToken cancellationToken = default) =>
            Task.FromResult(string.Equals(jti, RevokedJti, StringComparison.Ordinal));

        public Task MarkRevokedAsync(
            string jti,
            DateTimeOffset expiresAt,
            CancellationToken cancellationToken = default)
        {
            MarkedJti = jti;
            MarkedExpiration = expiresAt;
            RevokedJti = jti;
            return Task.CompletedTask;
        }
    }
}
