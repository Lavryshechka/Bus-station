PRAGMA foreign_keys = ON;

-- Автобусы
CREATE TABLE IF NOT EXISTS Buses (
    gos_nomer   TEXT PRIMARY KEY,
    marka       TEXT NOT NULL,
    model       TEXT NOT NULL,
    capacity    INTEGER NOT NULL CHECK (capacity > 0),
    year_made   INTEGER NOT NULL CHECK (year_made BETWEEN 1980 AND 2100),
    year_repair INTEGER CHECK (year_repair IS NULL OR year_repair >= year_made),
    probeg      INTEGER NOT NULL DEFAULT 0 CHECK (probeg >= 0),
    photo       BLOB
);

-- Водители
CREATE TABLE IF NOT EXISTS Drivers (
    tab_nomer  INTEGER PRIMARY KEY,
    fio        TEXT NOT NULL,
    birth_year INTEGER NOT NULL CHECK (birth_year BETWEEN 1930 AND 2100),
    stazh      INTEGER NOT NULL CHECK (stazh >= 0),
    category   TEXT NOT NULL CHECK (category IN ('D', 'E')),
    class      INTEGER NOT NULL CHECK (class IN (1, 2, 3))
);

-- Маршруты
CREATE TABLE IF NOT EXISTS Routes (
    route_code   TEXT PRIMARY KEY,
    start_point  TEXT NOT NULL,
    end_point    TEXT NOT NULL,
    depart_time  TEXT NOT NULL,   -- формат ЧЧ:ММ
    travel_time  TEXT NOT NULL    -- формат ЧЧ:ММ
);

-- Промежуточные пункты маршрута
CREATE TABLE IF NOT EXISTS RouteStops (
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    route_code  TEXT NOT NULL REFERENCES Routes(route_code) ON DELETE CASCADE,
    stop_name   TEXT NOT NULL,
    stop_order  INTEGER NOT NULL CHECK (stop_order > 0),
    UNIQUE (route_code, stop_order)
);

-- Дни отправления (1 = понедельник ... 7 = воскресенье)
CREATE TABLE IF NOT EXISTS RouteDays (
    id           INTEGER PRIMARY KEY AUTOINCREMENT,
    route_code   TEXT NOT NULL REFERENCES Routes(route_code) ON DELETE CASCADE,
    day_of_week  INTEGER NOT NULL CHECK (day_of_week BETWEEN 1 AND 7),
    UNIQUE (route_code, day_of_week)
);

-- Рейсы
CREATE TABLE IF NOT EXISTS Trips (
    id           INTEGER PRIMARY KEY AUTOINCREMENT,
    trip_date    TEXT NOT NULL,   -- формат ГГГГ-ММ-ДД
    route_code   TEXT NOT NULL REFERENCES Routes(route_code),
    tab_nomer    INTEGER NOT NULL REFERENCES Drivers(tab_nomer),
    gos_nomer    TEXT NOT NULL REFERENCES Buses(gos_nomer),
    tickets_sold INTEGER NOT NULL CHECK (tickets_sold >= 0),
    revenue      REAL NOT NULL CHECK (revenue >= 0)
);

CREATE INDEX IF NOT EXISTS idx_trips_date ON Trips(trip_date);

-- Проданных билетов не может быть больше, чем мест в автобусе
CREATE TRIGGER IF NOT EXISTS trg_trips_capacity_ins
BEFORE INSERT ON Trips
WHEN NEW.tickets_sold > (SELECT capacity FROM Buses WHERE gos_nomer = NEW.gos_nomer)
BEGIN
    SELECT RAISE(ABORT, 'Продано билетов больше, чем мест в автобусе');
END;

CREATE TRIGGER IF NOT EXISTS trg_trips_capacity_upd
BEFORE UPDATE ON Trips
WHEN NEW.tickets_sold > (SELECT capacity FROM Buses WHERE gos_nomer = NEW.gos_nomer)
BEGIN
    SELECT RAISE(ABORT, 'Продано билетов больше, чем мест в автобусе');
END;
