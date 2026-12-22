using System.Data;
using Microsoft.Data.Sqlite;

namespace BusStation;

// Вся работа с базой данных SQLite находится в этом классе.
public static class Db
{
    private static readonly string FilePath = Path.Combine(AppContext.BaseDirectory, "buses.db");

    private static string ConnectionString => $"Data Source={FilePath}";

    // Создает таблицы; при самом первом запуске добавляет тестовые данные.
    public static void Init()
    {
        bool isNew = !File.Exists(FilePath);
        ExecScript(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "schema.sql")));
        if (isNew)
            ExecScript(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "seed.sql")));
    }

    private static SqliteConnection Open()
    {
        var conn = new SqliteConnection(ConnectionString);
        conn.Open();
        using var pragma = conn.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON;";
        pragma.ExecuteNonQuery();
        return conn;
    }

    private static SqliteCommand Build(SqliteConnection conn, string sql, (string Name, object? Value)[] ps)
    {
        var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (name, value) in ps)
            cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return cmd;
    }

    public static void ExecScript(string sql)
    {
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    public static int Exec(string sql, params (string Name, object? Value)[] ps)
    {
        using var conn = Open();
        using var cmd = Build(conn, sql, ps);
        return cmd.ExecuteNonQuery();
    }

    public static object? Scalar(string sql, params (string Name, object? Value)[] ps)
    {
        using var conn = Open();
        using var cmd = Build(conn, sql, ps);
        var result = cmd.ExecuteScalar();
        return result == DBNull.Value ? null : result;
    }

    // Выполняет несколько команд как одну транзакцию: либо все, либо ничего.
    public static void RunBatch(List<(string Sql, (string Name, object? Value)[] Ps)> commands)
    {
        using var conn = Open();
        using var tx = conn.BeginTransaction();
        foreach (var (sql, ps) in commands)
        {
            using var cmd = Build(conn, sql, ps);
            cmd.Transaction = tx;
            cmd.ExecuteNonQuery();
        }
        tx.Commit();
    }

    // Читает результат запроса в DataTable. Тип каждого столбца определяется по всем строкам.
    public static DataTable Query(string sql, params (string Name, object? Value)[] ps)
    {
        using var conn = Open();
        using var cmd = Build(conn, sql, ps);
        using var reader = cmd.ExecuteReader();

        int count = reader.FieldCount;
        var names = new string[count];
        for (int i = 0; i < count; i++)
            names[i] = reader.GetName(i);

        var rows = new List<object?[]>();
        while (reader.Read())
        {
            var row = new object?[count];
            for (int i = 0; i < count; i++)
                row[i] = reader.IsDBNull(i) ? null : reader.GetValue(i);
            rows.Add(row);
        }

        var table = new DataTable();
        var types = new Type[count];
        for (int i = 0; i < count; i++)
        {
            types[i] = InferType(rows, i);
            table.Columns.Add(names[i], types[i]);
        }

        foreach (var row in rows)
        {
            var values = new object[count];
            for (int i = 0; i < count; i++)
                values[i] = Convert(row[i], types[i]);
            table.Rows.Add(values);
        }
        return table;
    }

    private static Type InferType(List<object?[]> rows, int col)
    {
        bool anyLong = false, anyDouble = false, anyBytes = false, anyOther = false;
        foreach (var r in rows)
        {
            switch (r[col])
            {
                case null: break;
                case long: anyLong = true; break;
                case double: anyDouble = true; break;
                case byte[]: anyBytes = true; break;
                default: anyOther = true; break;
            }
        }
        if (anyBytes && !anyOther && !anyLong && !anyDouble) return typeof(byte[]);
        if (anyOther || anyBytes) return typeof(string);
        if (anyDouble) return typeof(double);
        if (anyLong) return typeof(long);
        return typeof(string);
    }

    private static object Convert(object? value, Type type)
    {
        if (value == null) return DBNull.Value;
        if (type == typeof(double)) return System.Convert.ToDouble(value);
        if (type == typeof(string)) return System.Convert.ToString(value, System.Globalization.CultureInfo.CurrentCulture) ?? "";
        return value;
    }

    // Переводит технические ошибки базы данных в понятные сообщения.
    public static string Explain(Exception ex)
    {
        var m = ex.Message;
        if (m.Contains("FOREIGN KEY"))
            return "Операция невозможна: запись связана с другими данными (например, на неё ссылаются рейсы) " +
                   "или ссылается на несуществующую запись.";
        if (m.Contains("UNIQUE") || m.Contains("PRIMARY KEY"))
            return "Запись с таким ключом (номером, шифром) уже существует.";
        if (m.Contains("CHECK constraint"))
            return "Значение не подходит по ограничениям: проверьте годы, категорию (D или E), " +
                   "классность (1–3), отрицательные числа.";
        if (m.Contains("NOT NULL"))
            return "Не заполнено обязательное поле.";
        return m;
    }
}
