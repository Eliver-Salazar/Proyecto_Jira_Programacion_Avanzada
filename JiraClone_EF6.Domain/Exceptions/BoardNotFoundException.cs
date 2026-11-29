using System;

namespace JiraClone_EF6.Domain.Exceptions
{
    /// <summary>
    /// El tablero no existe, está inactivo o pertenece a otro proyecto.
    /// </summary>
    public sealed class BoardNotFoundException : Exception
    {
        public BoardNotFoundException()
            : base("El tablero no existe en este proyecto.")
        {
        }
    }
}
