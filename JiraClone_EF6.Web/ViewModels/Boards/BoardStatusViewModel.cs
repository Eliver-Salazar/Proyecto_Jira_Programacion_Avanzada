using System;

namespace JiraClone_EF6.Web.ViewModels.Boards
{
    /// <summary>
    /// Estado asignado a una columna, listo para mostrarse en pantalla.
    /// </summary>
    public sealed class BoardStatusViewModel
    {
        public int WorkflowStatusId { get; set; }
        public string Name { get; set; }

        // Código guardado en SQL: TODO, IN_PROGRESS o DONE.
        public string Category { get; set; }

        // Texto legible para mostrar en pantalla.
        public string CategoryLabel
        {
            get
            {
                switch (Category)
                {
                    case "TODO":
                        return "Por hacer";
                    case "IN_PROGRESS":
                        return "En curso";
                    case "DONE":
                        return "Hecho";
                    default:
                        return Category;
                }
            }
        }
    }
}
