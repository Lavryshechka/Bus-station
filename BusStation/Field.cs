namespace BusStation;

public enum Kind
{
    Text,
    Int,
    Decimal,
    Date,
    Time,
    Lookup,     // выпадающий список из запроса (столбцы value и text)
    Choice,     // выпадающий список строк
    ChoiceInt,  // выпадающий список чисел
    Photo
}

// Описание одного поля формы редактирования.
public class Field
{
    public string Column { get; set; } = "";
    public string Label { get; set; } = "";
    public Kind Kind { get; set; }
    public bool Required { get; set; } = true;
    public bool IsKey { get; set; }              // ключ вводится при добавлении и не меняется при правке
    public string? LookupSql { get; set; }
    public string[]? Choices { get; set; }
}
