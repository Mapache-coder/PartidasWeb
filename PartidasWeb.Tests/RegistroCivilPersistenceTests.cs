using Microsoft.EntityFrameworkCore;
using PartidasWeb.Data;
using PartidasWeb.Models;
using PartidasWeb.Services;
using Xunit;

namespace PartidasWeb.Tests;

public sealed class RegistroCivilPersistenceTests
{
    [Fact]
    public async Task AddActa_NormalizesFieldsAndStoresAudit()
    {
        await using var fixture = await PersistenceTestFixture.CreateAsync();
        await using var db = fixture.CreateContext();
        var expediente = new Expediente
        {
            NumeroExpediente = "EXP-001",
            CiudadanoId = "12345678",
            TipoActa = TipoActa.Nacimiento
        };
        db.Expedientes.Add(expediente);
        await db.SaveChangesAsync();

        var result = await new RegistroCivilPersistenceService(db).AddActaAsync(
            ValidActa(expediente.ExpedienteId, "  15-A "),
            new OperationContext(Guid.NewGuid(), " operador "));

        Assert.True(result.Succeeded);
        Assert.Equal("15-A", result.Value!.NumeroActa);
        Assert.Equal("JUAN PEREZ", result.Value.TitularPrincipal);
        Assert.Single(await db.AuditoriaLogs.ToListAsync());
    }

    [Fact]
    public async Task AddActa_RejectsExactDuplicate()
    {
        await using var fixture = await PersistenceTestFixture.CreateAsync();
        await using var db = fixture.CreateContext();
        var expediente = await CreateExpedienteAsync(db, "EXP-002");
        var service = new RegistroCivilPersistenceService(db);

        Assert.True((await service.AddActaAsync(ValidActa(expediente.ExpedienteId, "20"), Context())).Succeeded);
        var duplicate = await service.AddActaAsync(ValidActa(expediente.ExpedienteId, "20"), Context());

        Assert.False(duplicate.Succeeded);
        Assert.Equal(PersistenceFailure.Duplicate, duplicate.Failure);
        Assert.Equal("ACTA_DUPLICADA", duplicate.ErrorCode);
        Assert.Equal(1, await db.ActasRegistrales.CountAsync());
        Assert.Equal(1, await db.Set<ParticipanteRegistral>().CountAsync());
        Assert.Equal(1, await db.Set<PersonaRegistral>().CountAsync());
        var audit = Assert.Single(await db.AuditoriaLogs.Where(x => x.CodigoError == "ACTA_DUPLICADA").ToListAsync());
        Assert.Equal(ResultadoAuditoria.Rechazo, audit.Resultado);
    }

    [Fact]
    public async Task AddActa_ReturnsPotentialMatchWarning()
    {
        await using var fixture = await PersistenceTestFixture.CreateAsync();
        await using var db = fixture.CreateContext();
        var first = await CreateExpedienteAsync(db, "EXP-003");
        var second = await CreateExpedienteAsync(db, "EXP-004");
        var service = new RegistroCivilPersistenceService(db);

        await service.AddActaAsync(ValidActa(first.ExpedienteId, "30", TipoActa.Nacimiento), Context());
        var result = await service.AddActaAsync(
            ValidActa(second.ExpedienteId, "31", TipoActa.Matrimonio),
            Context());

        Assert.True(result.Succeeded);
        Assert.Contains("COINCIDENCIA_TITULAR_REVISAR", result.Warnings!);
    }

    [Fact]
    public async Task TransitionExpediente_RejectsInvalidTransition()
    {
        await using var fixture = await PersistenceTestFixture.CreateAsync();
        await using var db = fixture.CreateContext();
        var expediente = await CreateExpedienteAsync(db, "EXP-005");

        var result = await new RegistroCivilPersistenceService(db).TransitionExpedienteAsync(
            expediente.ExpedienteId,
            EstadoExpediente.Entregado,
            Context());

        Assert.False(result.Succeeded);
        Assert.Equal(PersistenceFailure.InvalidTransition, result.Failure);
        Assert.Equal(EstadoExpediente.Borrador, (await db.Expedientes.SingleAsync()).Estado);
    }

    [Fact]
    public async Task TransitionExpediente_RejectsStaleRowVersion()
    {
        await using var fixture = await PersistenceTestFixture.CreateAsync();
        await using var db = fixture.CreateContext();
        var expediente = await CreateExpedienteAsync(db, "EXP-007");

        var result = await new RegistroCivilPersistenceService(db).TransitionExpedienteAsync(
            expediente.ExpedienteId,
            EstadoExpediente.PendientePago,
            Context(),
            [0, 0, 0, 0, 0, 0, 0, 0]);

        Assert.False(result.Succeeded);
        Assert.Equal(PersistenceFailure.Concurrency, result.Failure);
        Assert.Equal(EstadoExpediente.Borrador, (await db.Expedientes.SingleAsync()).Estado);
    }

    [Fact]
    public async Task Payment_IsIdempotent()
    {
        await using var fixture = await PersistenceTestFixture.CreateAsync();
        await using var db = fixture.CreateContext();
        var expediente = await CreateExpedienteAsync(db, "EXP-006");
        var service = new PaymentPersistenceService(db);
        var request = new PaymentRequest(expediente.ExpedienteId, "idem-1", "SAT-1", 25.50m, "pen", Context());

        var first = await service.CreateOrGetAsync(request);
        var second = await service.CreateOrGetAsync(request);

        Assert.True(first.Succeeded);
        Assert.True(second.Succeeded);
        Assert.Equal(first.Value!.PagoSatId, second.Value!.PagoSatId);
        Assert.Equal(1, await db.PagosSat.CountAsync());
    }

    [Fact]
    public async Task Payment_RejectsMissingExpedienteAndAuditsFailure()
    {
        await using var fixture = await PersistenceTestFixture.CreateAsync();
        await using var db = fixture.CreateContext();
        var request = new PaymentRequest(Guid.NewGuid(), "idem-missing", "SAT-MISSING", 10m, "PEN", Context());

        var result = await new PaymentPersistenceService(db).CreateOrGetAsync(request);

        Assert.False(result.Succeeded);
        Assert.Equal(PersistenceFailure.NotFound, result.Failure);
        Assert.Equal("EXPEDIENTE_NO_ENCONTRADO", result.ErrorCode);
        Assert.Contains(await db.AuditoriaLogs.ToListAsync(), x => x.CodigoError == "EXPEDIENTE_NO_ENCONTRADO");
    }

    private static OperationContext Context() => new(Guid.NewGuid(), "tester");

    private static ActaRegistral ValidActa(Guid expedienteId, string numero, TipoActa tipo = TipoActa.Nacimiento) =>
        new()
        {
            ExpedienteId = expedienteId,
            TipoActa = tipo,
            NumeroActa = numero,
            Anio = 2026,
            TitularPrincipal = "Juan Perez",
            DniTitularPrincipal = "12345678",
            DocumentoFuenteHash = new string('A', 64),
            DocumentoFuenteRef = "documentos/acta.pdf"
        };

    private static async Task<Expediente> CreateExpedienteAsync(AuditoriaDbContext db, string number)
    {
        var expediente = new Expediente
        {
            NumeroExpediente = number,
            CiudadanoId = number,
            TipoActa = TipoActa.Nacimiento
        };
        db.Expedientes.Add(expediente);
        await db.SaveChangesAsync();
        return expediente;
    }
}
