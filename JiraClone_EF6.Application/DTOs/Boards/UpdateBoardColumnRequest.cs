using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace JiraClone_EF6.Application.DTOs.Boards
{
    /// <summary>
    /// Datos necesarios para editar una columna existente.
    /// </summary>
    public sealed class UpdateBoardColumnRequest
    {
        public int ProjectId { get; set; }
        public int BoardId { get; set; }
        public int BoardColumnId { get; set; }
        public string Name { get; set; }

        // Null significa sin límite WIP.
        public int? WipLimit { get; set; }
    }
}

