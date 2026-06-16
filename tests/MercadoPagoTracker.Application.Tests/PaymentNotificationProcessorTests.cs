using MercadoPagoTracker.Application.Dtos;
using MercadoPagoTracker.Application.Ports;
using MercadoPagoTracker.Application.Services;
using MercadoPagoTracker.Domain.Aggregates;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace MercadoPagoTracker.Application.Tests;

public class PaymentNotificationProcessorTests
{
    private readonly Mock<IMercadoPagoClient> _mpClientMock = new();
    private readonly Mock<ITransaccionRepository> _transaccionRepoMock = new();
    private readonly Mock<ICuentaMercadoPagoRepository> _cuentaRepoMock = new();
    private readonly Mock<ITokenProtector> _tokenProtectorMock = new();

    private PaymentNotificationProcessor CrearSut() => new(
        _mpClientMock.Object,
        _transaccionRepoMock.Object,
        _cuentaRepoMock.Object,
        _tokenProtectorMock.Object,
        NullLogger<PaymentNotificationProcessor>.Instance);

    private void ConfigurarCuentaActiva()
    {
        var cuenta = CuentaMercadoPago.Crear("Cliente Demo", "token-protegido", "secret");
        _cuentaRepoMock.Setup(r => r.GetUnicaCuentaActivaAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(cuenta);
        _tokenProtectorMock.Setup(t => t.Unprotect("token-protegido")).Returns("token-real");
    }

    [Fact]
    public async Task ProcessAsync_PagoNuevoAprobado_DeberiaCrearTransaccionYGuardar()
    {
        ConfigurarCuentaActiva();

        _mpClientMock.Setup(c => c.GetPaymentAsync("token-real", "999", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MpPaymentResponse("999", "approved", 500m, "ARS"));

        _transaccionRepoMock.Setup(r => r.FindByMpPaymentIdAsync("999", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Transaccion?)null);

        var sut = CrearSut();
        await sut.ProcessAsync("999", CancellationToken.None);

        _transaccionRepoMock.Verify(r => r.AddAsync(It.IsAny<Transaccion>(), It.IsAny<CancellationToken>()), Times.Once);
        _transaccionRepoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProcessAsync_PagoNuevoPending_NoDeberiaCrearTransaccion()
    {
        ConfigurarCuentaActiva();

        _mpClientMock.Setup(c => c.GetPaymentAsync("token-real", "999", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MpPaymentResponse("999", "pending", 500m, "ARS"));

        _transaccionRepoMock.Setup(r => r.FindByMpPaymentIdAsync("999", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Transaccion?)null);

        var sut = CrearSut();
        await sut.ProcessAsync("999", CancellationToken.None);

        _transaccionRepoMock.Verify(r => r.AddAsync(It.IsAny<Transaccion>(), It.IsAny<CancellationToken>()), Times.Never);
        _transaccionRepoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ProcessAsync_PagoExistenteAhoraRefunded_DeberiaRevertirYGuardar()
    {
        ConfigurarCuentaActiva();

        var transaccionExistente = Transaccion.CrearAprobada(
            Guid.NewGuid(),
            new Domain.ValueObjects.MercadoPagoPaymentId("999"),
            new Domain.ValueObjects.Dinero(500m, "ARS"));

        _mpClientMock.Setup(c => c.GetPaymentAsync("token-real", "999", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MpPaymentResponse("999", "refunded", 500m, "ARS"));

        _transaccionRepoMock.Setup(r => r.FindByMpPaymentIdAsync("999", It.IsAny<CancellationToken>()))
            .ReturnsAsync(transaccionExistente);

        var sut = CrearSut();
        await sut.ProcessAsync("999", CancellationToken.None);

        Assert.Equal(Domain.ValueObjects.EstadoTransaccion.Refunded, transaccionExistente.Estado);
        _transaccionRepoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProcessAsync_SinCuentaActiva_DeberiaLanzarExcepcion()
    {
        _cuentaRepoMock.Setup(r => r.GetUnicaCuentaActivaAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((CuentaMercadoPago?)null);

        var sut = CrearSut();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => sut.ProcessAsync("999", CancellationToken.None));
    }
}
