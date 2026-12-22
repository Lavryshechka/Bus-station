namespace BusStation;

// Описание вкладок: какие таблицы, какие поля и заголовки столбцов.
public static class Entities
{
    public static EntityPanel Buses() => new(
        "Buses", "gos_nomer", Queries.BusesList,
        new[]
        {
            new Field { Column = "gos_nomer", Label = "Гос. номер", Kind = Kind.Text, IsKey = true },
            new Field { Column = "marka", Label = "Марка", Kind = Kind.Text },
            new Field { Column = "model", Label = "Модель", Kind = Kind.Text },
            new Field { Column = "capacity", Label = "Вместимость (мест)", Kind = Kind.Int },
            new Field { Column = "year_made", Label = "Год выпуска", Kind = Kind.Int },
            new Field { Column = "year_repair", Label = "Год капитального ремонта", Kind = Kind.Int, Required = false },
            new Field { Column = "probeg", Label = "Пробег на начало года, км", Kind = Kind.Int },
            new Field { Column = "photo", Label = "Фотография", Kind = Kind.Photo, Required = false }
        },
        new[]
        {
            ("gos_nomer", "Гос. номер"), ("marka", "Марка"), ("model", "Модель"),
            ("capacity", "Мест"), ("year_made", "Год выпуска"), ("year_repair", "Год кап. ремонта"),
            ("probeg", "Пробег, км"), ("photo", "Фото")
        });

    public static EntityPanel Drivers() => new(
        "Drivers", "tab_nomer", Queries.DriversList,
        new[]
        {
            new Field { Column = "tab_nomer", Label = "Табельный номер", Kind = Kind.Int, IsKey = true },
            new Field { Column = "fio", Label = "ФИО", Kind = Kind.Text },
            new Field { Column = "birth_year", Label = "Год рождения", Kind = Kind.Int },
            new Field { Column = "stazh", Label = "Стаж работы, лет", Kind = Kind.Int },
            new Field { Column = "category", Label = "Категория", Kind = Kind.Choice, Choices = new[] { "D", "E" } },
            new Field { Column = "class", Label = "Классность", Kind = Kind.ChoiceInt, Choices = new[] { "1", "2", "3" } }
        },
        new[]
        {
            ("tab_nomer", "Таб. №"), ("fio", "ФИО"), ("birth_year", "Год рождения"),
            ("stazh", "Стаж, лет"), ("category", "Категория"), ("class", "Классность")
        });

    public static EntityPanel Trips() => new(
        "Trips", "id", Queries.TripsList,
        new[]
        {
            new Field { Column = "trip_date", Label = "Дата рейса", Kind = Kind.Date },
            new Field
            {
                Column = "route_code", Label = "Маршрут", Kind = Kind.Lookup,
                LookupSql = "SELECT route_code AS value, route_code || ' · ' || start_point || ' — ' || end_point AS text " +
                            "FROM Routes ORDER BY route_code"
            },
            new Field
            {
                Column = "tab_nomer", Label = "Водитель", Kind = Kind.Lookup,
                LookupSql = "SELECT tab_nomer AS value, tab_nomer || ' · ' || fio AS text FROM Drivers ORDER BY fio"
            },
            new Field
            {
                Column = "gos_nomer", Label = "Автобус", Kind = Kind.Lookup,
                LookupSql = "SELECT gos_nomer AS value, gos_nomer || ' · ' || marka || ' ' || model || ' (' || capacity || ' мест)' AS text " +
                            "FROM Buses ORDER BY gos_nomer"
            },
            new Field { Column = "tickets_sold", Label = "Продано билетов", Kind = Kind.Int },
            new Field { Column = "revenue", Label = "Выручка, руб.", Kind = Kind.Decimal }
        },
        new[]
        {
            ("id", "№"), ("trip_date", "Дата"), ("route_code", "Шифр"), ("route_name", "Маршрут"),
            ("fio", "Водитель"), ("gos_nomer", "Автобус"), ("tickets_sold", "Билетов"), ("revenue", "Выручка, руб.")
        });
}
