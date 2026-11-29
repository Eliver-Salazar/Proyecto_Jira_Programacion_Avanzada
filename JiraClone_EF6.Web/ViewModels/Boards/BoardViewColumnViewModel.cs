using System.Collections.Generic;

namespace JiraClone_EF6.Web.ViewModels.Boards
{
    /// <summary>
    /// Una columna del tablero con las tarjetas que contiene.
    /// </summary>
    public sealed class BoardViewColumnViewModel
    {
        public BoardViewColumnViewModel()
        {
            Cards = new List<BoardCardViewModel>();
        }

        public int BoardColumnId { get; set; }
        public string Name { get; set; }

        // Null significa sin límite WIP.
        public int? WipLimit { get; set; }

        public List<BoardCardViewModel> Cards { get; set; }

        // Cantidad de tarjetas mostradas en esta columna.
        public int CardCount
        {
            get { return Cards.Count; }
        }

        // Solo informativo: todavía no se impide superar el límite.
        public bool IsOverWipLimit
        {
            get { return WipLimit.HasValue && Cards.Count > WipLimit.Value; }
        }
    }
}
