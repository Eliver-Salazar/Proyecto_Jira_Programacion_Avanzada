using System.Collections.Generic;

namespace JiraClone_EF6.Application.DTOs.Boards
{
    /// <summary>
    /// Tablero completo para visualizar: columnas con sus estados y
    /// tarjetas ya ordenadas. Las tarjetas se agrupan por BoardColumnId.
    /// </summary>
    public sealed class BoardViewDto
    {
        public BoardViewDto()
        {
            Columns = new List<BoardColumnDto>();
            Cards = new List<BoardCardDto>();
        }

        public int ProjectId { get; set; }
        public int BoardId { get; set; }
        public string Name { get; set; }

        // KANBAN o SCRUM.
        public string BoardType { get; set; }

        public List<BoardColumnDto> Columns { get; set; }
        public List<BoardCardDto> Cards { get; set; }

        // Verdadero si había más tarjetas de las que se muestran.
        public bool HasMoreCards { get; set; }

        // Verdadero si el usuario puede mover tarjetas (MEMBER o ADMIN).
        // Solo sirve para mostrar u ocultar los controles: el permiso real
        // se vuelve a comprobar al mover.
        public bool CanMove { get; set; }
    }
}
