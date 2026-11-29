using System;

namespace JiraClone_EF6.Domain.Exceptions
{
    /// <summary>
    /// Representa el conflicto de un nombre de tablero ya usado en el proyecto.
    /// Evita exponer errores específicos de SQL Server a otras capas.
    /// </summary>
    public sealed class DuplicateBoardNameException : Exception
    {
        public DuplicateBoardNameException()
            : base("Ya existe un tablero con ese nombre en el proyecto.")
        {
        }

        public DuplicateBoardNameException(Exception innerException)
            : base("Ya existe un tablero con ese nombre en el proyecto.",
                  innerException)
        {
        }
    }
}
