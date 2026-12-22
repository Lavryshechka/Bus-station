using System.Globalization;

namespace BusStation;

// Окно маршрута: сам маршрут + промежуточные пункты + дни отправления (три таблицы сразу).
public class RouteDialog : Form
{
    private static readonly string[] DayNames = { "Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Вс" };

    private readonly string? _code;
    private readonly TextBox _txtCode = new() { Width = 280 };
    private readonly TextBox _txtStart = new() { Width = 280 };
    private readonly TextBox _txtEnd = new() { Width = 280 };
    private readonly TextBox _txtStops = new()
    {
        Width = 280,
        Height = 100,
        Multiline = true,
        AcceptsReturn = true,
        ScrollBars = ScrollBars.Vertical
    };
    private readonly DateTimePicker _dtDepart = new()
    {
        Width = 280,
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "HH:mm",
        ShowUpDown = true
    };
    private readonly DateTimePicker _dtTravel = new()
    {
        Width = 280,
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "HH:mm",
        ShowUpDown = true
    };
    private readonly CheckBox[] _days = new CheckBox[7];

    public RouteDialog(string? code)
    {
        _code = code;

        Text = code == null ? "Новый маршрут" : "Изменение маршрута";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        Font = new Font("Segoe UI", 9.5f);

        _dtDepart.Value = DateTime.Today.AddHours(8);
        _dtTravel.Value = DateTime.Today.AddHours(4);

        int y = 16;
        AddRow("Шифр маршрута *", _txtCode, ref y, 36);
        AddRow("Начальный пункт *", _txtStart, ref y, 36);
        AddRow("Конечный пункт *", _txtEnd, ref y, 36);
        AddRow("Время отправления *", _dtDepart, ref y, 36);
        AddRow("Время в пути (чч:мм) *", _dtTravel, ref y, 36);

        var daysPanel = new FlowLayoutPanel { Width = 280, Height = 62 };
        for (int i = 0; i < 7; i++)
        {
            _days[i] = new CheckBox { Text = DayNames[i], AutoSize = true, Margin = new Padding(0, 0, 10, 0) };
            daysPanel.Controls.Add(_days[i]);
        }
        AddRow("Дни отправления *", daysPanel, ref y, 70);
        AddRow("Промежуточные пункты (по одному в строке)", _txtStops, ref y, 112);

        var btnOk = new Button { Text = "Сохранить", Left = 215, Top = y + 8, Width = 130, Height = 30 };
        var btnCancel = new Button
        {
            Text = "Отмена",
            Left = 355,
            Top = y + 8,
            Width = 140,
            Height = 30,
            DialogResult = DialogResult.Cancel
        };
        btnOk.Click += OnOk;
        Controls.Add(btnOk);
        Controls.Add(btnCancel);
        AcceptButton = btnOk;
        CancelButton = btnCancel;
        ClientSize = new Size(520, y + 56);

        if (code != null) LoadExisting(code);
    }

    private void AddRow(string label, Control control, ref int y, int height)
    {
        Controls.Add(new Label { Text = label, Left = 16, Top = y + 4, Width = 190, Height = height - 8 });
        control.Left = 215;
        control.Top = y;
        Controls.Add(control);
        y += height;
    }

    private void LoadExisting(string code)
    {
        var route = Db.Query("SELECT * FROM Routes WHERE route_code = @c", ("@c", code));
        if (route.Rows.Count == 0) return;
        var r = route.Rows[0];

        _txtCode.Text = code;
        _txtCode.Enabled = false;
        _txtStart.Text = Convert.ToString(r["start_point"]) ?? "";
        _txtEnd.Text = Convert.ToString(r["end_point"]) ?? "";
        if (DateTime.TryParseExact(Convert.ToString(r["depart_time"]), "HH:mm", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var depart))
            _dtDepart.Value = depart;
        if (DateTime.TryParseExact(Convert.ToString(r["travel_time"]), "HH:mm", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var travel))
            _dtTravel.Value = travel;

        var stops = Db.Query("SELECT stop_name FROM RouteStops WHERE route_code = @c ORDER BY stop_order", ("@c", code));
        _txtStops.Lines = stops.Rows.Cast<System.Data.DataRow>()
            .Select(row => Convert.ToString(row["stop_name"]) ?? "")
            .ToArray();

        var days = Db.Query("SELECT day_of_week FROM RouteDays WHERE route_code = @c", ("@c", code));
        foreach (System.Data.DataRow row in days.Rows)
        {
            int d = Convert.ToInt32(row["day_of_week"]);
            if (d >= 1 && d <= 7) _days[d - 1].Checked = true;
        }
    }

    private void Warn(string text) =>
        MessageBox.Show(this, text, "Проверьте данные", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    private void OnOk(object? sender, EventArgs e)
    {
        var code = _txtCode.Text.Trim();
        var start = _txtStart.Text.Trim();
        var end = _txtEnd.Text.Trim();
        if (code.Length == 0) { Warn("Укажите шифр маршрута."); return; }
        if (start.Length == 0) { Warn("Укажите начальный пункт."); return; }
        if (end.Length == 0) { Warn("Укажите конечный пункт."); return; }

        var days = Enumerable.Range(0, 7).Where(i => _days[i].Checked).ToArray();
        if (days.Length == 0) { Warn("Отметьте хотя бы один день отправления."); return; }

        var stops = _txtStops.Lines.Select(s => s.Trim()).Where(s => s.Length > 0).ToList();
        var depart = _dtDepart.Value.ToString("HH:mm", CultureInfo.InvariantCulture);
        var travel = _dtTravel.Value.ToString("HH:mm", CultureInfo.InvariantCulture);

        var batch = new List<(string Sql, (string Name, object? Value)[] Ps)>();
        var routeParams = new (string Name, object? Value)[]
        {
            ("@c", code), ("@s", start), ("@e", end), ("@d", depart), ("@t", travel)
        };
        if (_code == null)
            batch.Add(("INSERT INTO Routes (route_code, start_point, end_point, depart_time, travel_time) " +
                       "VALUES (@c, @s, @e, @d, @t)", routeParams));
        else
            batch.Add(("UPDATE Routes SET start_point = @s, end_point = @e, depart_time = @d, travel_time = @t " +
                       "WHERE route_code = @c", routeParams));

        batch.Add(("DELETE FROM RouteStops WHERE route_code = @c", new (string Name, object? Value)[] { ("@c", code) }));
        batch.Add(("DELETE FROM RouteDays WHERE route_code = @c", new (string Name, object? Value)[] { ("@c", code) }));

        for (int i = 0; i < stops.Count; i++)
            batch.Add(("INSERT INTO RouteStops (route_code, stop_name, stop_order) VALUES (@c, @n, @o)",
                new (string Name, object? Value)[] { ("@c", code), ("@n", stops[i]), ("@o", i + 1) }));

        foreach (var d in days)
            batch.Add(("INSERT INTO RouteDays (route_code, day_of_week) VALUES (@c, @w)",
                new (string Name, object? Value)[] { ("@c", code), ("@w", d + 1) }));

        try
        {
            Db.RunBatch(batch);
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            Warn(Db.Explain(ex));
        }
    }
}
