using System;
using System.Data.Entity;
using JiraClone_EF6.Domain.Interfaces;

namespace JiraClone_EF6.Infrastructure.Repositories
{
    /// <summary>
    /// Abre transacciones sobre el contexto de la solicitud. Como Autofac
    /// entrega la misma instancia a todos los repositorios, lo que ejecuten
    /// mientras la transacción está abierta queda dentro de ella, incluido
    /// el procedimiento almacenado de cambio de estado de tareas.
    /// </summary>
    public sealed class BoardTransactionFactory : IBoardTransactionFactory
    {
        private readonly JiraCloneDBEntities1 _context;

        public BoardTransactionFactory(JiraCloneDBEntities1 context)
        {
            _context = context
                ?? throw new ArgumentNullException(nameof(context));
        }

        public IBoardTransaction Begin()
        {
            // Anidar transacciones aquí ocultaría errores de diseño.
            if (_context.Database.CurrentTransaction != null)
            {
                throw new InvalidOperationException(
                    "Ya hay una transacción abierta en esta solicitud.");
            }

            return new BoardTransaction(_context.Database.BeginTransaction());
        }

        /// <summary>
        /// Envuelve la transacción de EF6. Nunca llama a Rollback de forma
        /// explícita: dbo.usp_ChangeIssueStatus hace su propio ROLLBACK cuando
        /// falla, y deshacer dos veces provocaría un error nuevo. Al liberarse
        /// sin Commit, SqlClient deshace lo pendiente o reconoce que el
        /// servidor ya terminó la transacción.
        /// </summary>
        private sealed class BoardTransaction : IBoardTransaction
        {
            private readonly DbContextTransaction _transaction;

            public BoardTransaction(DbContextTransaction transaction)
            {
                _transaction = transaction;
            }

            public void Commit()
            {
                _transaction.Commit();
            }

            public void Dispose()
            {
                _transaction.Dispose();
            }
        }
    }
}
