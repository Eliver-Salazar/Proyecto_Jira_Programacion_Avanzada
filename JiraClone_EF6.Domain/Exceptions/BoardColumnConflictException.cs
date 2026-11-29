using System;

namespace JiraClone_EF6.Domain.Exceptions
{
    /// <summary>
    /// La configuración del tablero cambió o choca con una regla:
    /// un estado ya asignado a otra columna, o una modificación
    /// simultánea de las columnas por otro usuario.
    /// </summary>
    public sealed class BoardColumnConflictException : Exception
    {
        public BoardColumnConflictException(string message)
            : base(message)
        {
        }

        public BoardColumnConflictException(
            string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
