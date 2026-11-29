using System.Collections.Generic;

namespace JiraClone_EF6.Application.DTOs.Boards
{
    /// <summary>
    /// Columna de un tablero con los estados que contiene.
    /// </summary>
    public sealed class BoardColumnDto
    {
        public BoardColumnDto()
        {
            Statuses = new List<BoardStatusDto>();
        }

        public int BoardColumnId { get; set; }
        public int BoardId { get; set; }
        public string Name { get; set; }
        public int Position { get; set; }

        // Null significa sin límite WIP.
        public int? WipLimit { get; set; }

        public List<BoardStatusDto> Statuses { get; set; }
    }
}
