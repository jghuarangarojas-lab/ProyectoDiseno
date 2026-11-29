using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Auth.Api.Middleware;
using Auth.Application.Common.Interfaces;
using Auth.Application.Common.Models;
using Auth.Application.DTOs;
using Auth.Application.Services;
using Auth.Domain.Entities;
using Auth.Domain.Exceptions;
using Auth.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Auth.Tests;

/// <summary>
/// Un correo de recuperación fallido no debe dejar un token activo ni filtrar
/// el error del SMTP al cliente.
/// </summary>
public class PasswordRecoveryEmailFailureTests
{
    private const string Email = "usuario@ejemplo.com";

    [Fact]
    public async Task ForgotPassword_SmtpFails_RollsBackTokenAndThrowsDomainException()
    {
        var options = CreateInMemoryOptions();
        await using var dbContext = new AuthDbContext(options);
        await SeedUserAsync(dbContext);

        var emailSender = new FailingEmailSender();
        var service = new AuthService(
            dbContext,
            null!, // IJwtProvider no se usa en ForgotPasswordAsync.
            emailSender,
            Options.Create(new FrontendSettings()));

        var exception = await Assert.ThrowsAsync<EmailDeliveryUnavailableException>(
            () => service.ForgotPasswordAsync(
                new ForgotPasswordRequestDto { Email = Email },
                ipAddress: "127.0.0.1"));

        Assert.Equal(EmailDeliveryUnavailableException.DefaultMessage, exception.Message);
        Assert.Equal(1, emailSender.Attempts);

        await using var verificationContext = new AuthDbContext(options);
        Assert.Empty(await verificationContext.TokensRecuperacion.ToListAsync());
    }

    [Fact]
    public async Task SendPasswordRecovery_SmtpFails_RollsBackTokenAndThrowsDomainException()
    {
        var options = CreateInMemoryOptions();
        await using var dbContext = new AuthDbContext(options);
        var user = await SeedUserAsync(dbContext);

        var emailSender = new FailingEmailSender();
        var service = new AuthManagementService(
            dbContext,
            emailSender,
            Options.Create(new FrontendSettings()),
            new NoopRevocationCache());

        var exception = await Assert.ThrowsAsync<EmailDeliveryUnavailableException>(
            () => service.SendPasswordRecoveryAsync(user.PublicId, ipAddress: "127.0.0.1"));

        Assert.Equal(EmailDeliveryUnavailableException.DefaultMessage, exception.Message);
        Assert.Empty(dbContext.TokensRecuperacion);

        await using var verificationContext = new AuthDbContext(options);
        Assert.Empty(await verificationContext.TokensRecuperacion.ToListAsync());
    }

    [Fact]
    public async Task ExceptionHandlingMiddleware_EmailDeliveryUnavailable_Returns503ControlledMessage()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        var middleware = new ExceptionHandlingMiddleware(
            _ => throw new EmailDeliveryUnavailableException(),
            NullLogger<ExceptionHandlingMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        Assert.Equal(503, context.Response.StatusCode);
        context.Response.Body.Position = 0;
        var body = await new StreamReader(context.Response.Body, Encoding.UTF8).ReadToEndAsync();
        using var payload = JsonDocument.Parse(body);
        var message = payload.RootElement.GetProperty("error").GetString();
        Assert.Equal(EmailDeliveryUnavailableException.DefaultMessage, message);
        Assert.DoesNotContain("Stack trace", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("SMTP", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ForgotPassword_SmtpFails_PreviousRecoveryLinkRemainsValid()
    {
        var options = CreateInMemoryOptions();
        await using var dbContext = new AuthDbContext(options);
        var user = await SeedUserAsync(dbContext);

        const string tokenAnterior = "token-anterior-entregado";
        var anterior = TokenRecuperacion.Crear(user.Id, tokenAnterior, DateTime.UtcNow.AddMinutes(30));
        user.TokensRecuperacion.Add(anterior);
        dbContext.TokensRecuperacion.Add(anterior);
        await dbContext.SaveChangesAsync();

        var service = new AuthService(
            dbContext,
            null!,
            new FailingEmailSender(),
            Options.Create(new FrontendSettings()));

        await Assert.ThrowsAsync<EmailDeliveryUnavailableException>(() =>
            service.ForgotPasswordAsync(new ForgotPasswordRequestDto { Email = Email }, ipAddress: "127.0.0.1"));

        await using var verification = new AuthDbContext(options);
        var guardado = Assert.Single(await verification.TokensRecuperacion.ToListAsync());
        Assert.True(guardado.CoincideCon(tokenAnterior));
        Assert.True(guardado.EsValido);
        Assert.False(guardado.Usado);
    }

    [Fact]
    public async Task ForgotPassword_SmtpSucceeds_PreviousRecoveryLinkIsInvalidated()
    {
        var options = CreateInMemoryOptions();
        await using var dbContext = new AuthDbContext(options);
        var user = await SeedUserAsync(dbContext);

        var anterior = TokenRecuperacion.Crear(user.Id, "token-anterior", DateTime.UtcNow.AddMinutes(30));
        user.TokensRecuperacion.Add(anterior);
        dbContext.TokensRecuperacion.Add(anterior);
        await dbContext.SaveChangesAsync();

        var service = new AuthService(
            dbContext,
            null!,
            new NoopEmailSender(),
            Options.Create(new FrontendSettings()));

        await service.ForgotPasswordAsync(new ForgotPasswordRequestDto { Email = Email }, ipAddress: "127.0.0.1");

        Assert.Equal(2, dbContext.TokensRecuperacion.Count());
        Assert.True(anterior.Usado);
    }

    [Fact]
    public void EmailSettings_DefaultTimeout_IsFourSeconds()
    {
        Assert.Equal(4, new EmailSettings().TimeoutSeconds);
    }

    private static DbContextOptions<AuthDbContext> CreateInMemoryOptions() =>
        new DbContextOptionsBuilder<AuthDbContext>()
            .UseInMemoryDatabase($"auth-recovery-{Guid.NewGuid():N}")
            .Options;

    private static async Task<User> SeedUserAsync(AuthDbContext dbContext)
    {
        var role = new Role(Role.Names.Admin);
        var user = User.Create(
            "recoveryuser",
            "hash-de-prueba",
            Email,
            role.Name,
            "Usuario de prueba");
        user.AssignRole(role);

        dbContext.Roles.Add(role);
        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();
        return user;
    }

    private sealed class FailingEmailSender : IEmailSender
    {
        public int Attempts { get; private set; }

        public Task SendAsync(
            string to,
            string subject,
            string bodyHtml,
            CancellationToken cancellationToken = default)
        {
            Attempts++;
            throw new InvalidOperationException("SMTP caído: detalle interno que no debe filtrarse.");
        }
    }

    private sealed class NoopEmailSender : IEmailSender
    {
        public Task SendAsync(
            string to,
            string subject,
            string bodyHtml,
            CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class NoopRevocationCache : IRevocationCache
    {
        public bool IsRevoked(string jti) => false;

        public void MarkRevoked(string jti, DateTimeOffset expiresAt)
        {
        }
    }
}
