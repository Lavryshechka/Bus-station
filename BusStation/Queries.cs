namespace BusStation;

// Все SQL-запросы приложения собраны здесь.
public static class Queries
{
    public const string BusesList = """
SELECT gos_nomer, marka, model, capacity, year_made, year_repair, probeg,
       CASE WHEN photo IS NULL THEN 'нет' ELSE 'есть' END AS photo
FROM Buses
ORDER BY gos_nomer
""";

    public const string DriversList = """
SELECT tab_nomer, fio, birth_year, stazh, category, "class"
FROM Drivers
ORDER BY fio
""";

    public const string RoutesList = """
SELECT r.route_code,
       r.start_point,
       r.end_point,
       r.depart_time,
       r.travel_time,
       (SELECT group_concat(CASE d.day_of_week WHEN 1 THEN 'Пн' WHEN 2 THEN 'Вт' WHEN 3 THEN 'Ср' WHEN 4 THEN 'Чт' WHEN 5 THEN 'Пт' WHEN 6 THEN 'Сб' ELSE 'Вс' END, ', ')
          FROM (SELECT day_of_week FROM RouteDays WHERE route_code = r.route_code ORDER BY day_of_week) AS d) AS days,
       (SELECT group_concat(s.stop_name, ' → ')
          FROM (SELECT stop_name FROM RouteStops WHERE route_code = r.route_code ORDER BY stop_order) AS s) AS stops
FROM Routes r
ORDER BY r.route_code
""";

    public const string TripsList = """
SELECT t.id, t.trip_date, t.route_code,
       r.start_point || ' — ' || r.end_point AS route_name,
       d.fio, t.gos_nomer, t.tickets_sold, t.revenue
FROM Trips t
JOIN Routes r ON r.route_code = t.route_code
JOIN Drivers d ON d.tab_nomer = t.tab_nomer
ORDER BY t.trip_date DESC, t.id DESC
""";

    // ---------- Отчеты ----------

    public const string RevenueByRoute = """
SELECT r.route_code AS "Шифр",
       r.start_point || ' — ' || r.end_point AS "Маршрут",
       COUNT(t.id) AS "Рейсов",
       COALESCE(SUM(t.tickets_sold), 0) AS "Билетов",
       COALESCE(SUM(t.revenue), 0) AS "Выручка"
FROM Routes r
LEFT JOIN Trips t ON t.route_code = r.route_code AND t.trip_date BETWEEN @from AND @to
GROUP BY r.route_code
ORDER BY "Выручка" DESC
""";

    public const string RevenueByDriver = """
SELECT d.tab_nomer AS "Таб. №",
       d.fio AS "ФИО",
       COUNT(t.id) AS "Рейсов",
       COALESCE(SUM(t.tickets_sold), 0) AS "Билетов",
       COALESCE(SUM(t.revenue), 0) AS "Выручка"
FROM Drivers d
LEFT JOIN Trips t ON t.tab_nomer = d.tab_nomer AND t.trip_date BETWEEN @from AND @to
GROUP BY d.tab_nomer
ORDER BY "Выручка" DESC
""";

    public const string BusLoad = """
SELECT b.gos_nomer AS "Гос. номер",
       b.marka || ' ' || b.model AS "Автобус",
       b.capacity AS "Мест",
       COUNT(t.id) AS "Рейсов",
       COALESCE(ROUND(AVG(t.tickets_sold * 100.0 / b.capacity), 1), 0) AS "Средняя загрузка, %",
       COALESCE(SUM(t.revenue), 0) AS "Выручка"
FROM Buses b
LEFT JOIN Trips t ON t.gos_nomer = b.gos_nomer AND t.trip_date BETWEEN @from AND @to
GROUP BY b.gos_nomer
ORDER BY "Средняя загрузка, %" DESC
""";

    public const string TripsReport = """
SELECT t.trip_date AS "Дата",
       t.route_code AS "Шифр",
       r.start_point || ' — ' || r.end_point AS "Маршрут",
       d.fio AS "Водитель",
       t.gos_nomer AS "Автобус",
       t.tickets_sold AS "Билетов",
       t.revenue AS "Выручка"
FROM Trips t
JOIN Routes r ON r.route_code = t.route_code
JOIN Drivers d ON d.tab_nomer = t.tab_nomer
WHERE t.trip_date BETWEEN @from AND @to
ORDER BY t.trip_date, t.id
""";

    public const string Schedule =
        "SELECT route_code AS \"Шифр\", start_point AS \"Откуда\", end_point AS \"Куда\", " +
        "depart_time AS \"Отправление\", travel_time AS \"В пути\", days AS \"Дни\", stops AS \"Остановки\" FROM (" +
        RoutesList + ")";
}
