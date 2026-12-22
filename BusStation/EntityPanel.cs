using System.Data;
using System.Text;

namespace BusStation;

// Вкладка со списком записей и кнопками «Добавить / Изменить / Удалить» + поиск.
public class EntityPanel : UserControl
{
    protected readonly string Table;
    protected readonly string KeyColumn;
    protected readonly Field[] Fields;
    private readonly string _listSql;
    private readonly (string Column, string Header)[] _headers;
    private readonly DataGridView _grid;
    private readonly TextBox _search;
    private DataTable? _data;

    public EntityPanel(string table, string keyColumn, string listSql, Field[] fields,
        (string Column, string Header)[] headers)
    {
        Table = table;
        KeyColumn = keyColumn;
        _listSql = listSql;
        Fields = fields;
        _headers = headers;
        Dock = DockStyle.Fill;

        _grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells,
            RowHeadersVisible = false,
            BackgroundColor = SystemColors.Window
        };

        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(8, 8, 8, 0) };
        var btnAdd = new Button { Text = "Добавить", Width = 100, Height = 30 };
        var btnEdit = new Button { Text = "Изменить", Width = 100, Height = 30 };
        var btnDelete = new Button { Text = "Удалить", Width = 100, Height = 30 };
        _search = new TextBox { Width = 240, PlaceholderText = "Поиск по таблице…", Margin = new Padding(30, 4, 0, 0) };
        top.Controls.Add(btnAdd);
        top.Controls.Add(btnEdit);
        top.Controls.Add(btnDelete);
        top.Controls.Add(_search);

        btnAdd.Click += (_, _) => OnAdd();
        btnEdit.Click += (_, _) => OnEdit();
        btnDelete.Click += (_, _) => OnDelete();
        _grid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0) OnEdit();
        };
        _search.TextChanged += (_, _) => ApplyFilter();

        Controls.Add(_grid);
        Controls.Add(top);

        Reload();
    }

    public void Reload()
    {
        try
        {
            var keep = SelectedKey();
            _data = Db.Query(_listSql);
            _grid.DataSource = _data.DefaultView;

            foreach (var (column, header) in _headers)
                if (_grid.Columns.Contains(column))
                    _grid.Columns[column].HeaderText = header;
            foreach (DataGridViewColumn col in _grid.Columns)
                if (col.ValueType == typeof(double))
                    col.DefaultCellStyle.Format = "N2";

            ApplyFilter();

            if (keep != null)
                foreach (DataGridViewRow row in _grid.Rows)
                    if (Equals(row.Cells[KeyColumn].Value, keep))
                    {
                        _grid.CurrentCell = row.Cells[0];
                        break;
                    }
        }
        catch (Exception ex)
        {
            Error(Db.Explain(ex));
        }
    }

    private void ApplyFilter()
    {
        if (_data == null) return;
        var text = _search.Text.Trim();
        if (text.Length == 0)
        {
            _data.DefaultView.RowFilter = "";
            return;
        }
        var escaped = Escape(text);
        var parts = _data.Columns.Cast<DataColumn>()
            .Where(c => c.DataType != typeof(byte[]))
            .Select(c => $"Convert([{c.ColumnName}], 'System.String') LIKE '%{escaped}%'");
        _data.DefaultView.RowFilter = string.Join(" OR ", parts);
    }

    private static string Escape(string text)
    {
        var sb = new StringBuilder();
        foreach (var ch in text)
        {
            if (ch == '\'') sb.Append("''");
            else if (ch is '[' or ']' or '%' or '*') sb.Append('[').Append(ch).Append(']');
            else sb.Append(ch);
        }
        return sb.ToString();
    }

    protected object? SelectedKey()
    {
        if (_grid.CurrentRow == null) return null;
        var value = _grid.CurrentRow.Cells[KeyColumn].Value;
        return value == DBNull.Value ? null : value;
    }

    protected void Info(string text) =>
        MessageBox.Show(FindForm(), text, "Подсказка", MessageBoxButtons.OK, MessageBoxIcon.Information);

    protected void Error(string text) =>
        MessageBox.Show(FindForm(), text, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);

    protected virtual void OnAdd()
    {
        using var dlg = new EditDialog("Добавление записи", Fields, null);
        if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
            Save(dlg.Result, null);
    }

    protected virtual void OnEdit()
    {
        var key = SelectedKey();
        if (key == null)
        {
            Info("Сначала выберите запись в таблице.");
            return;
        }
        DataRow existing;
        try
        {
            var rows = Db.Query($"SELECT * FROM {Table} WHERE {KeyColumn} = @k", ("@k", key));
            if (rows.Rows.Count == 0)
            {
                Reload();
                return;
            }
            existing = rows.Rows[0];
        }
        catch (Exception ex)
        {
            Error(Db.Explain(ex));
            return;
        }
        using var dlg = new EditDialog("Изменение записи", Fields, existing);
        if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
            Save(dlg.Result, key);
    }

    protected virtual void OnDelete()
    {
        var key = SelectedKey();
        if (key == null)
        {
            Info("Сначала выберите запись в таблице.");
            return;
        }
        if (MessageBox.Show(FindForm(), "Удалить выбранную запись?", "Подтверждение",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;
        try
        {
            Db.Exec($"DELETE FROM {Table} WHERE {KeyColumn} = @k", ("@k", key));
        }
        catch (Exception ex)
        {
            Error(Db.Explain(ex));
            return;
        }
        Reload();
    }

    private void Save(Dictionary<string, object?> values, object? key)
    {
        try
        {
            if (key == null)
            {
                var cols = Fields.Select(f => f.Column).ToArray();
                var sql = $"INSERT INTO {Table} ({string.Join(", ", cols.Select(c => $"\"{c}\""))}) " +
                          $"VALUES ({string.Join(", ", cols.Select(c => "@" + c))})";
                Db.Exec(sql, cols.Select(c => ("@" + c, values[c])).ToArray());
            }
            else
            {
                var editable = Fields.Where(f => !f.IsKey).ToArray();
                var sets = string.Join(", ", editable.Select(f => $"\"{f.Column}\" = @{f.Column}"));
                var ps = editable.Select(f => ("@" + f.Column, values[f.Column]))
                    .Append(("@__key", key))
                    .ToArray();
                Db.Exec($"UPDATE {Table} SET {sets} WHERE {KeyColumn} = @__key", ps);
            }
        }
        catch (Exception ex)
        {
            Error(Db.Explain(ex));
            return;
        }
        Reload();
    }
}
