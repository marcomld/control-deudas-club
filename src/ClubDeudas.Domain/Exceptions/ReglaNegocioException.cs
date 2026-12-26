namespace ClubDeudas.Domain.Exceptions;

/// <summary>
/// Excepción para violaciones de reglas de negocio financieras y operativas.
/// </summary>
public class ReglaNegocioException : Exception
{
    public ReglaNegocioException(string mensaje) : base(mensaje)
    {
    }

    public ReglaNegocioException(string mensaje, Exception innerException) : base(mensaje, innerException)
    {
    }
}
