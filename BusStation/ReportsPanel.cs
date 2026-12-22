using System.Data;
using System.Globalization;
using System.Text;

namespace BusStation;

// Вкладка «Отчеты»: выбираем отчет и период, получаем таблицу, можно сохранить в CSV (открывается в Excel).
public class ReportsPanel : UserControl
{
    private sealed record Report(string Name, string Sql, bool UsesPeriod);

    private readonly Report[] _reports =
    {
        new("Выручка по маршрутам", Queries.RevenueByRoute, true),
        new("Выручка по водителям", Queries.RevenueByDriver, true),
        new("Загрузка автобусов", Queries.BusLoad, true),
        new("Список рейсов за период", Queries.TripsReport, true),
        new("Расписание маршрутов", Queries.Schedule, false)
    };

    private readonly ComboBox _cmbReport;
    private readonly DateTimePicker _from;
    private readonly DateTimePicker _to;
    private readonly DataGridView _grid;
    private readonly Label _total;
    private DataTable? _result;

    public ReportsPanel()
    {
        Dock = DockStyle.Fill;

        _cmbReport = new ComboBox { Width = 260, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(0, 4, 0, 0) };
        foreach (var r in _reports) _cmbReport.Items.Add(r.Name);
        _cmbReport.SelectedIndex = 0;

        _from = new DateTimePicker { Width = 110, Format = DateTimePickerFormat.Short, Margin = new Padding(0, 4, 0, 0) };
        _to = new DateTimePicker { Width = 110, Format = DateTimePickerFormat.Short, Margin = new Padding(0, 4, 0, 0) };
        SetDefaultPeriod();

        var btnRun = new Button { Text = "Сформировать", Width = 120, Height = 30 };
        var btnCsv = new Button { Text = "Сохранить в CSV", Width = 130, Height = 30 };
        btnRun.Click += (_, _) => RunReport();
        btnCsv.Click += (_, _) => SaveCsv();
        _cmbReport.SelectedIndexChanged += (_, _) =>
        {
            bool period = _reports[_cmbReport.SelectedIndex].UsesPeriod;
            _from.Enabled = period;
            _to.Enabled = period;
        };

        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(8, 8, 8, 0) };
        top.Controls.Add(MakeLabel("Отчет:"));
        top.Controls.Add(_cmbReport);
        top.Controls.Add(MakeLabel("с"));
        top.Controls.Add(_from);
        top.Controls.Add(MakeLabel("по"));
        top.Controls.Add(_to);
        top.Controls.Add(btnRun);
        top.Controls.Add(btnCsv);

        _total = new Label { Dock = DockStyle.Bottom, Height = 30, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 0, 0) };

        _grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells,
            RowHeadersVisible = false,
            BackgroundColor = SystemColors.Window
        };

        Controls.Add(_grid);
        Controls.Add(_total);
        Controls.Add(top);

        RunReport();
    }

    private static Label MakeLabel(string text) =>
        new() { Text = text, AutoSize = true, Margin = new Padding(8, 8, 4, 0) };

    private void SetDefaultPeriod()
    {
        try
        {
            if (Db.Scalar("SELECT MIN(trip_date) FROM Trips") is string min &&
                DateTime.TryParseExact(min, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var a))
                _from.Value = a;
            if (Db.Scalar("SELECT MAX(trip_date) FROM Trips") is string max &&
                DateTime.TryParseExact(max, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var b))
                _to.Value = b;
        }
        catch
        {
            // период по умолчанию не критичен
        }
    }

    private void RunReport()
    {
        if (_cmbReport.SelectedIndex < 0) return;
        var report = _reports[_cmbReport.SelectedIndex];
        if (report.UsesPeriod && _from.Value.Date > _to.Value.Date)
        {
            MessageBox.Show(FindForm(), "Дата «с» не может быть позже даты «по».", "Проверьте данные",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            var ps = report.UsesPeriod
                ? new (string Name, object? Value)[]
                {
                    ("@from", _from.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                    ("@to", _to.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
                }
                : Array.Empty<(string Name, object? Value)>();

            _result = Db.Query(report.Sql, ps);
            _grid.DataSource = _result;
            foreach (DataGridViewColumn col in _grid.Columns)
                if (col.ValueType == typeof(double))
                    col.DefaultCellStyle.Format = "N2";

            if (_result.Columns.Contains("Выручка"))
            {
                double sum = _result.Rows.Cast<DataRow>()
                    .Sum(r => r["Выручка"] == DBNull.Value ? 0.0 : Convert.ToDouble(r["Выручка"]));
                _total.Text = $"Итого выручка: {sum:N2} руб.   Строк в отчете: {_result.Rows.Count}";
            }
            else
            {
                _total.Text = $"Строк в отчете: {_result.Rows.Count}";
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(FindForm(), Db.Explain(ex), "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void SaveCsv()
    {
        if (_result == null || _result.Columns.Count == 0) return;
        using var dlg = new SaveFileDialog { Filter = "CSV (Excel)|*.csv", FileName = "report.csv" };
        if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;

        var sb = new StringBuilder();
        sb.AppendLine(string.Join(";", _result.Columns.Cast<DataColumn>().Select(c => Csv(c.ColumnName))));
        foreach (DataRow row in _result.Rows)
            sb.AppendLine(string.Join(";", row.ItemArray.Select(v =>
                Csv(v == null || v == DBNull.Value ? "" : Convert.ToString(v, CultureInfo.CurrentCulture) ?? ""))));

        try
        {
            File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
            MessageBox.Show(FindForm(), "Файл сохранен.", "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(FindForm(), ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static string Csv(string value) =>
        value.IndexOfAny(new[] { ';', '"', '\n', '\r' }) >= 0
            ? "\"" + value.Replace("\"", "\"\"") + "\""
            : value;
}
