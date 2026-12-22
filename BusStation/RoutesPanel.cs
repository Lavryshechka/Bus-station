namespace BusStation;

// Вкладка «Маршруты»: правка идет через отдельное окно RouteDialog.
public class RoutesPanel : EntityPanel
{
    public RoutesPanel() : base(
        "Routes", "route_code", Queries.RoutesList, Array.Empty<Field>(),
        new[]
        {
            ("route_code", "Шифр"), ("start_point", "Начальный пункт"), ("end_point", "Конечный пункт"),
            ("depart_time", "Отправление"), ("travel_time", "В пути"), ("days", "Дни отправления"),
            ("stops", "Промежуточные пункты")
        })
    {
    }

    protected override void OnAdd()
    {
        using var dlg = new RouteDialog(null);
        if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
            Reload();
    }

    protected override void OnEdit()
    {
        if (SelectedKey() is not string code)
        {
            Info("Сначала выберите маршрут в таблице.");
            return;
        }
        using var dlg = new RouteDialog(code);
        if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
            Reload();
    }
}
