namespace BusStation;

public class MainForm : Form
{
    public MainForm()
    {
        Text = "Учет пассажирских автоперевозок";
        Width = 1180;
        Height = 700;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5f);

        var tabs = new TabControl { Dock = DockStyle.Fill };
        AddTab(tabs, "Автобусы", Entities.Buses());
        AddTab(tabs, "Водители", Entities.Drivers());
        AddTab(tabs, "Маршруты", new RoutesPanel());
        AddTab(tabs, "Рейсы", Entities.Trips());
        AddTab(tabs, "Отчеты", new ReportsPanel());

        // При возврате на вкладку список обновляется (данные могли измениться на другой вкладке).
        tabs.SelectedIndexChanged += (_, _) =>
        {
            var page = tabs.SelectedTab;
            if (page != null && page.Controls.Count > 0 && page.Controls[0] is EntityPanel panel)
                panel.Reload();
        };

        Controls.Add(tabs);
    }

    private static void AddTab(TabControl tabs, string title, Control content)
    {
        var page = new TabPage(title);
        page.Controls.Add(content);
        tabs.TabPages.Add(page);
    }
}
