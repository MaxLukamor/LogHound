### Роли в команде
| Ф.И.О. | GitHub | Роль в команде |
| :--- | :--- | :--- |
| Лукьянченко Максим РПО-3 | [MaxLukamor](https://github.com/MaxLukamor) | Кодер |
| Павельев Андрей РПО-3 | [andreyp2881](https://github.com/andreyp2881-hue) | Ревьюер |
| Ергаков Роман РПО-3 | [Legeono1](https://github.com/Legeono1) | Тестер |


### Сборка проекта
```bash
dotnet build
```

### Запуск тестов
```bash
dotnet test
```

### Запуск CLI-утилиты
Для запуска передайте путь к файлу логов первым аргументом после `--`:
```bash
dotnet run --project LogHound.Cli -- путь/к/файлу/access.log
```

### Структура

- LogHound.Core - логика (парсер, детекторы)
- LogHound.Cli - консольная программа
- LogHound.Tests - тесты
