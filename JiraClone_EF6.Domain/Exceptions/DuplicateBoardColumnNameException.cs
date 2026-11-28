using System;

namespace JiraClone_EF6.Domain.Exceptions
{
    /// <summary>
    /// Ya existe una columna con ese nombre en el tablero.
    /// Evita exponer errores específicos de SQL Server a otras capas.
    /// </summary>
    public sealed class DuplicateBoardColumnNameException : Exception
    {
        public DuplicateBoardColumnNameException()
            : base("Ya existe una columna con ese nombre en el tablero.")
        {
        }

        public DuplicateBoardColumnNameException(Exception innerException)
            : base("Ya existe una columna con ese nombre en el tablero.",
                  innerException)
        {
        }
    }
}
