using System;

namespace JiraClone_EF6.Domain.Exceptions
{
    /// <summary>
    /// La columna de destino ya alcanzó su límite de trabajo en curso (WIP).
    /// </summary>
    public sealed class BoardWipLimitException : Exception
    {
        public BoardWipLimitException(string columnName, int wipLimit)
            : base("La columna \"" + columnName + "\" alcanzó su límite WIP de "
                   + wipLimit + " tarjeta(s).")
        {
            ColumnName = columnName;
            WipLimit = wipLimit;
        }

        public string ColumnName { get; private set; }
        public int WipLimit { get; private set; }
    }
}
