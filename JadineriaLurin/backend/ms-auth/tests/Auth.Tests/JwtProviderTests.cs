using System;
using System.Collections.Generic;
using Auth.Application.Common.Interfaces;
using Auth.Application.Common.Models;
using Auth.Domain.Entities;
using Auth.Infrastructure.Services;
using Microsoft.Extensions.Options;
using Xunit;

namespace Auth.Tests;

public class JwtProviderTests
{
    [Fact]
    public void GenerateToken_ReturnsNonEmptyToken()
    {
        var settings = Options.Create(new JwtSettings
        {
            SecretKey = "this_is_a_very_long_secret_key_for_testing_purposes_123456",
            Issuer = "test-issuer",
            Audience = "test-audience",
            ExpirationMinutes = 60
        });
        var user = User.Create(
            "testuser",
            "hash-de-prueba",
            "test@example.com",
            Role.Names.Admin,
            "Usuario de prueba");

        IJwtProvider provider = new JwtProvider(settings);
        var result = provider.GenerateToken(user, new List<string> { "auth.read" });

        Assert.False(string.IsNullOrWhiteSpace(result.Token));
        Assert.True(result.ExpiresAtUtc > DateTime.UtcNow);
        Assert.False(string.IsNullOrWhiteSpace(result.Jti));
    }
}
