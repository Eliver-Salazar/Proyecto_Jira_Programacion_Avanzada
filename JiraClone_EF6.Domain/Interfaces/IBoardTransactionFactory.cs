namespace JiraClone_EF6.Domain.Interfaces
{
    /// <summary>
    /// Abre una transacción sobre el mismo contexto de la solicitud que usan
    /// los demás repositorios, de modo que todo lo que se ejecute mientras
    /// está abierta (incluido el cambio de estado de una tarea) se confirme
    /// o se deshaga junto. Application no conoce Entity Framework: por eso
    /// la transacción se pide a través de este contrato.
    /// </summary>
    public interface IBoardTransactionFactory
    {
        // Lanza InvalidOperationException si ya hay una transacción abierta.
        IBoardTransaction Begin();
    }
}
