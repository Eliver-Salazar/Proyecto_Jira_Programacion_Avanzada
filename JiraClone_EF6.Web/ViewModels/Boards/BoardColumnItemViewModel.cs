using System.Collections.Generic;

namespace JiraClone_EF6.Web.ViewModels.Boards
{
    /// <summary>
    /// Una columna del tablero con los estados que contiene.
    /// </summary>
    public sealed class BoardColumnItemViewModel
    {
        public BoardColumnItemViewModel()
        {
            Statuses = new List<BoardStatusViewModel>();
        }

        public int BoardColumnId { get; set; }
        public string Name { get; set; }
        public int Position { get; set; }

        // Null significa sin límite WIP.
        public int? WipLimit { get; set; }

        public List<BoardStatusViewModel> Statuses { get; set; }
    }
}
