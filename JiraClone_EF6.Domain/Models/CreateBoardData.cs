using System;

namespace JiraClone_EF6.Domain.Models
{
    /// <summary>
    /// Datos ya validados y normalizados para insertar un tablero.
    /// Application los prepara; el repositorio solo los persiste.
    /// </summary>
    public sealed class CreateBoardData
    {
        public int ProjectId { get; set; }
        public string Name { get; set; }

        // Null cuando el usuario no escribió descripción.
        public string Description { get; set; }

        public string BoardType { get; set; }
    }
}
