namespace JiraClone_EF6.Domain.Models
{
    /// <summary>
    /// Datos ya validados y normalizados para insertar una columna.
    /// La posición no se recibe: la calcula el repositorio al final.
    /// </summary>
    public sealed class CreateBoardColumnData
    {
        public int BoardId { get; set; }
        public string Name { get; set; }
        public int? WipLimit { get; set; }
    }
}
