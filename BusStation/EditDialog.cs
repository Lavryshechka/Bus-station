using System.Data;
using System.Globalization;

namespace BusStation;

// Универсальное окно добавления / редактирования записи. Строится по списку полей.
public class EditDialog : Form
{
    private readonly Field[] _fields;
    private readonly bool _isEdit;
    private readonly Dictionary<string, Control> _controls = new();
    private readonly Dictionary<string, byte[]?> _photos = new();
    private readonly Dictionary<string, PictureBox> _pictures = new();

    public Dictionary<string, object?> Result { get; } = new();

    public EditDialog(string title, Field[] fields, DataRow? existing)
    {
        _fields = fields;
        _isEdit = existing != null;

        Text = title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        Font = new Font("Segoe UI", 9.5f);

        int y = 16;
        foreach (var f in fields)
        {
            var label = new Label
            {
                Text = f.Label + (f.Required ? " *" : ""),
                Left = 16,
                Top = y + 4,
                Width = 190,
                Height = 24
            };
            Controls.Add(label);

            object? value = null;
            if (existing != null && existing.Table.Columns.Contains(f.Column) && existing[f.Column] != DBNull.Value)
                value = existing[f.Column];

            var control = CreateControl(f, value);
            control.Left = 215;
            control.Top = y;
            if (_isEdit && f.IsKey) control.Enabled = false;
            Controls.Add(control);
            _controls[f.Column] = control;

            y += f.Kind == Kind.Photo ? 140 : 36;
        }

        var btnOk = new Button { Text = "Сохранить", Left = 215, Top = y + 8, Width = 110, Height = 30 };
        var btnCancel = new Button
        {
            Text = "Отмена",
            Left = 335,
            Top = y + 8,
            Width = 110,
            Height = 30,
            DialogResult = DialogResult.Cancel
        };
        btnOk.Click += OnOk;
        Controls.Add(btnOk);
        Controls.Add(btnCancel);
        AcceptButton = btnOk;
        CancelButton = btnCancel;

        ClientSize = new Size(480, y + 56);
    }

    private Control CreateControl(Field f, object? value)
    {
        switch (f.Kind)
        {
            case Kind.Text:
            case Kind.Int:
            case Kind.Decimal:
                return new TextBox
                {
                    Width = 250,
                    Text = value == null ? "" : Convert.ToString(value, CultureInfo.CurrentCulture) ?? ""
                };

            case Kind.Date:
            {
                var picker = new DateTimePicker { Width = 250, Format = DateTimePickerFormat.Short };
                if (value is string s &&
                    DateTime.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                    picker.Value = date;
                return picker;
            }

            case Kind.Time:
            {
                var picker = new DateTimePicker
                {
                    Width = 250,
                    Format = DateTimePickerFormat.Custom,
                    CustomFormat = "HH:mm",
                    ShowUpDown = true
                };
                if (value is string s &&
                    DateTime.TryParseExact(s, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
                    picker.Value = time;
                else
                    picker.Value = DateTime.Today.AddHours(8);
                return picker;
            }

            case Kind.Lookup:
            {
                var combo = new ComboBox { Width = 250, DropDownStyle = ComboBoxStyle.DropDownList };
                combo.DisplayMember = "text";
                combo.ValueMember = "value";
                combo.DataSource = Db.Query(f.LookupSql!);
                if (value != null) combo.SelectedValue = value;
                return combo;
            }

            case Kind.Choice:
            case Kind.ChoiceInt:
            {
                var combo = new ComboBox { Width = 250, DropDownStyle = ComboBoxStyle.DropDownList };
                combo.Items.AddRange(f.Choices!);
                if (value != null)
                    combo.SelectedItem = Convert.ToString(value, CultureInfo.InvariantCulture);
                if (combo.SelectedIndex < 0 && combo.Items.Count > 0)
                    combo.SelectedIndex = 0;
                return combo;
            }

            case Kind.Photo:
            {
                var panel = new Panel { Width = 250, Height = 130 };
                var pic = new PictureBox
                {
                    Left = 0,
                    Top = 0,
                    Width = 160,
                    Height = 120,
                    BorderStyle = BorderStyle.FixedSingle,
                    SizeMode = PictureBoxSizeMode.Zoom
                };
                var btnPick = new Button { Text = "Выбрать…", Left = 168, Top = 0, Width = 82, Height = 28 };
                var btnClear = new Button { Text = "Убрать", Left = 168, Top = 34, Width = 82, Height = 28 };
                _photos[f.Column] = value as byte[];
                _pictures[f.Column] = pic;
                ShowPhoto(f.Column);
                btnPick.Click += (_, _) => PickPhoto(f.Column);
                btnClear.Click += (_, _) =>
                {
                    _photos[f.Column] = null;
                    ShowPhoto(f.Column);
                };
                panel.Controls.Add(pic);
                panel.Controls.Add(btnPick);
                panel.Controls.Add(btnClear);
                return panel;
            }

            default:
                throw new NotSupportedException();
        }
    }

    private void ShowPhoto(string column)
    {
        var pic = _pictures[column];
        pic.Image?.Dispose();
        pic.Image = null;
        var bytes = _photos[column];
        if (bytes == null) return;
        try
        {
            pic.Image = Image.FromStream(new MemoryStream(bytes));
        }
        catch
        {
            _photos[column] = null;
        }
    }

    private void PickPhoto(string column)
    {
        using var dlg = new OpenFileDialog { Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp;*.gif" };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        if (new FileInfo(dlg.FileName).Length > 5 * 1024 * 1024)
        {
            Warn("Файл слишком большой (максимум 5 МБ).");
            return;
        }
        _photos[column] = File.ReadAllBytes(dlg.FileName);
        ShowPhoto(column);
    }

    private void Warn(string text) =>
        MessageBox.Show(this, text, "Проверьте данные", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    private void OnOk(object? sender, EventArgs e)
    {
        Result.Clear();
        foreach (var f in _fields)
        {
            if (_isEdit && f.IsKey) continue;
            var c = _controls[f.Column];
            object? v = null;

            switch (f.Kind)
            {
                case Kind.Text:
                {
                    var s = ((TextBox)c).Text.Trim();
                    v = s.Length == 0 ? null : s;
                    break;
                }
                case Kind.Int:
                {
                    var s = ((TextBox)c).Text.Trim();
                    if (s.Length > 0)
                    {
                        if (!int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n))
                        {
                            Warn($"Поле «{f.Label}» должно быть целым числом.");
                            return;
                        }
                        v = n;
                    }
                    break;
                }
                case Kind.Decimal:
                {
                    var s = ((TextBox)c).Text.Trim().Replace(',', '.');
                    if (s.Length > 0)
                    {
                        if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d))
                        {
                            Warn($"Поле «{f.Label}» должно быть числом.");
                            return;
                        }
                        v = d;
                    }
                    break;
                }
                case Kind.Date:
                    v = ((DateTimePicker)c).Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                    break;
                case Kind.Time:
                    v = ((DateTimePicker)c).Value.ToString("HH:mm", CultureInfo.InvariantCulture);
                    break;
                case Kind.Lookup:
                    v = ((ComboBox)c).SelectedValue;
                    break;
                case Kind.Choice:
                    v = ((ComboBox)c).SelectedItem as string;
                    break;
                case Kind.ChoiceInt:
                {
                    var sel = ((ComboBox)c).SelectedItem as string;
                    if (sel != null) v = int.Parse(sel, CultureInfo.InvariantCulture);
                    break;
                }
                case Kind.Photo:
                    v = _photos[f.Column];
                    break;
            }

            if (v == null && f.Required)
            {
                Warn($"Заполните поле «{f.Label}».");
                return;
            }
            Result[f.Column] = v;
        }
        DialogResult = DialogResult.OK;
    }
}
