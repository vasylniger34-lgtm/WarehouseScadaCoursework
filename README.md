# Automated Warehouse SCADA System (Coursework — Variant 18)

Веборієнтована SCADA-система диспетчерського керування автоматизованим складським комплексом (**Варіант №18**).

**Технології:** C#, .NET 9, ASP.NET Core MVC, Razor, Chart.js, MQTT (MQTTnet), Entity Framework Core (SQLite, Code First), ASP.NET Core Identity (RBAC), Telegram Bot API (`User Secrets`), xUnit.

---

## Структура рішення (`WarehouseScadaCoursework.sln`)

| Проєкт | Призначення |
|---|---|
| `WarehouseScada.Core` | Доменні моделі 8 датчиків, 5 підсистем, `HysteresisEvaluator`, DTO команд керування (`ActuatorCommand`, `SetpointCommand`, `ScenarioCommand`) |
| `AutomatedWarehouseSimulator` | Консольний симулятор об'єкта з двостороннім MQTT: публікація телеметрії та станів, приймання команд `AUTO`/`MANUAL`, уставок і сценаріїв аварій |
| `WarehouseScada.Web` | SCADA-вебзастосунок: мнемосхема, ручне/авто керування, уставки, тренди Chart.js, історія + CSV-експорт, журнал подій, RBAC (`Admin`, `Technician`, `Operator`), Telegram-сповіщення |
| `WarehouseScada.Tests` | Модульні тести **xUnit** (13 тестів: гістерезис, валідація уставок, ручне/авто керування, `AlarmMonitor`) |

---

## Карта MQTT-тем

| Напрямок | Тема | Опис |
|---|---|---|
| Simulator → Web | `warehouse/1/sensors/#` | Телеметрія 8 датчиків (`value`, `unit`, `measuredAtUtc`) |
| Simulator → Web | `warehouse/1/actuators/+/state` | Retained-стан механізмів (`isOn`, `mode`, `onLevel`, `offLevel`, `reason`) |
| Web → Simulator | `warehouse/1/commands/actuators/{id}` | Команди `AUTO` / `MANUAL ON` / `MANUAL OFF` |
| Web → Simulator | `warehouse/1/commands/setpoints/{id}` | Оновлення уставок гістерезису (`onLevel`, `offLevel`) |
| Web → Simulator | `warehouse/1/commands/sim/scenario` | Сценарії симуляції (`NORMAL`, `ALARM_CO2`, `ALARM_COLD`) |

---

## Запуск та тестування

```bash
# 1. Налаштування секретів Telegram (без збереження в репозиторії)
cd WarehouseScada.Web
dotnet user-secrets set "Telegram:BotToken" "<YOUR_BOT_TOKEN>"
dotnet user-secrets set "Telegram:ChatId" "<YOUR_CHAT_ID>"

# 2. Запуск тестів
dotnet test ../WarehouseScadaCoursework.sln

# 3. Запуск (потрібен MQTT-брокер на 127.0.0.1:1883)
dotnet run --project ../AutomatedWarehouseSimulator -- --continuous
dotnet run --project .
```

**Обліковий запис адміністратора за замовчуванням:** `admin@warehouse.local` / `Admin12345`

---

## Скріншоти роботи системи

### Мнемосхема (нормальний режим і ручне керування `MANUAL`)
![Нормальний режим](screenshots/cw_02_mnemonic_normal.png)
![Ручне керування](screenshots/cw_03_manual_control.png)

### Аварійний режим CO₂ та Тренди (Chart.js)
![Аварія CO2](screenshots/cw_05_alarm_state.png)
![Тренди](screenshots/cw_06_trends.png)

### Уставки, Історія / CSV, Журнал подій та Telegram
![Уставки](screenshots/cw_04_settings_setpoints.png)
![Історія та CSV](screenshots/cw_07_history_csv.png)
![Журнал подій](screenshots/cw_08_journal.png)
![Telegram сповіщення](screenshots/cw_10_notifications.png)
![Чат Telegram](screenshots/cw_13_telegram_chat.png)

### Розмежування доступу (RBAC) та Модульні тести (xUnit)
![Користувачі](screenshots/cw_09_rbac_users.png)
![Access Denied](screenshots/cw_11_rbac_denied.png)
![xUnit тести](screenshots/cw_12_tests.png)
