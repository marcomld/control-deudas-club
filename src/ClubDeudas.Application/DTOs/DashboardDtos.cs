namespace ClubDeudas.Application.DTOs;

public sealed record AlertaMoraDto(
    Guid ClienteId,
    string NombreCompleto,
    string? Telefono,
    decimal SaldoPendiente,
    int DiasAtraso,
    DateTime ConsumoMasAntiguoFecha);

public sealed record DashboardResumenDto(
    string NombreClub,
    string MonedaSimbolo,
    int DiasUmbralMora,
    decimal TotalPorCobrar,
    decimal CobradoHoy,
    decimal CobradoMes,
    int TotalClientesActivos,
    int ClientesConDeuda,
    int ClientesEnMora,
    IReadOnlyList<AlertaMoraDto> AlertasEnMora);

public sealed record ConfiguracionSistemaDto(
    string NombreClub,
    int DiasUmbralMora,
    string MonedaSimbolo);
