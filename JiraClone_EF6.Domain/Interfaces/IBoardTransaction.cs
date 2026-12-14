using System;

namespace JiraClone_EF6.Domain.Interfaces
{
    /// <summary>
    /// Transacción de base de datos abierta por el módulo de tableros.
    /// Si se libera sin llamar a Commit, todos sus cambios se deshacen.
    /// </summary>
    public interface IBoardTransaction : IDisposable
    {
        // Confirma los cambios hechos desde que se abrió la transacción.
        void Commit();
    }
}
