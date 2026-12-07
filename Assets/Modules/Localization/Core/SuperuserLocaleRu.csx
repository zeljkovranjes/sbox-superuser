/// <summary>Russian (ru) translations for the Superuser admin menu, loaded on demand.</summary>
public static class SuperuserLocaleRu
{
	public static void Fill( Dictionary<string, string> d )
	{
		Nav( d );
		Actions( d );
		Home( d );
		Players( d );
		PlayersProfile( d );
		Bans( d );
		Commands( d );
		Settings( d );
		Ranks( d );
		Logs( d );
		Modules( d );
		CAnticheat( d );
		CAnticheatChecks( d );
		PrefixesAndMaps( d );
		Common( d );
	}

	static void Nav( Dictionary<string, string> d )
	{
		d["Home"] = "Главная";
		d["Players"] = "Игроки";
		d["Bans"] = "Баны";
		d["Commands"] = "Команды";
		d["Settings"] = "Настройки";
		d["Ranks"] = "Ранги";
		d["Logs"] = "Журналы";
		d["Modules"] = "Модули";
		d["Maps"] = "Карты";
		d["Prefixes"] = "Префиксы";
		d["CAnticheat"] = "CAnticheat";
		d["Search"] = "Поиск";
		d["Search sections, players, commands and settings"] = "Поиск разделов, игроков, команд и настроек";
		d["Go to a section, player, command or setting"] = "Перейти к разделу, игроку, команде или настройке";
		d["In its own window: click to bring it to the front"] = "В отдельном окне: нажмите, чтобы вынести вперёд";
		d["Bring it back here"] = "Вернуть сюда";
		d["This section is already in its own window."] = "Этот раздел уже открыт в отдельном окне.";
		d["This section stopped working"] = "Этот раздел перестал работать";
	}

	static void Actions( Dictionary<string, string> d )
	{
		d["Save"] = "Сохранить";
		d["Cancel"] = "Отмена";
		d["Close"] = "Закрыть";
		d["Delete"] = "Удалить";
		d["Remove"] = "Убрать";
		d["Add"] = "Добавить";
		d["Reset"] = "Сбросить";
		d["Revert"] = "Вернуть";
		d["Retry"] = "Повторить";
		d["Undo"] = "Отменить";
		d["Redo"] = "Повторить действие";
		d["Open"] = "Открыть";
		d["Copy"] = "Копировать";
		d["Clear"] = "Очистить";
		d["Clear filters"] = "Сбросить фильтры";
		d["Export"] = "Экспорт";
		d["Import"] = "Импорт";
		d["Refresh"] = "Обновить";
		d["Pin"] = "Закрепить";
		d["Unpin"] = "Открепить";
		d["Maximise"] = "Развернуть";
		d["Minimise"] = "Свернуть";
		d["Restore"] = "Восстановить";
		d["Show it"] = "Показать";
	}

	static void Home( Dictionary<string, string> d )
	{
		d["Server"] = "Сервер";
		d["Map"] = "Карта";
		d["Uptime"] = "Время работы";
		d["Staff online"] = "Админы в сети";
		d["Needs you"] = "Требует внимания";
		d["Nothing needs you right now"] = "Сейчас всё спокойно";
		d["Open reports"] = "Открытые жалобы";
		d["Open reports ({0})"] = "Открытые жалобы ({0})";
		d["Handle"] = "Рассмотреть";
		d["Dismiss"] = "Отклонить";
		d["Recent activity"] = "Недавние действия";
		d["All activity"] = "Вся активность";
		d["No staff actions yet"] = "Действий администрации пока нет";
		d["Waiting for the server"] = "Ожидание ответа сервера";
		d["Unnamed server"] = "Безымянный сервер";
		d["Open player profile"] = "Открыть профиль игрока";
		d["Handled report #{0}"] = "Жалоба №{0} рассмотрена";
		d["Dismissed report #{0}"] = "Жалоба №{0} отклонена";
		d["Workshop map {0}"] = "Карта из Мастерской {0}";
	}

	static void Players( Dictionary<string, string> d )
	{
		d["Online"] = "В сети";
		d["Recently left"] = "Недавно вышли";
		d["Name"] = "Имя";
		d["Rank"] = "Ранг";
		d["Ping"] = "Пинг";
		d["State"] = "Статус";
		d["Playtime"] = "Время в игре";
		d["Steam ID"] = "Steam ID";
		d["Player"] = "Игрок";
		d["Players on the server now"] = "Игроки на сервере сейчас";
		d["Nobody is online"] = "Никого нет в сети";
		d["Nobody left lately"] = "Недавно никто не выходил";
		d["Open profile"] = "Открыть профиль";
		d["Back to the players"] = "Назад к игрокам";
		d["Copy name"] = "Копировать имя";
		d["Copy Steam ID"] = "Копировать Steam ID";
		d["Kick"] = "Кикнуть";
		d["Ban"] = "Забанить";
		d["Gag"] = "Заглушить голос";
		d["Warn"] = "Предупредить";
		d["Ban permanently"] = "Забанить навсегда";
		d["Reason"] = "Причина";
		d["Recent reasons"] = "Недавние причины";
		d["Add note"] = "Добавить заметку";
		d["Notes"] = "Заметки";
		d["Warnings"] = "Предупреждения";
		d["History"] = "История";
		d["Moderation"] = "Модерация";
	}

	static void PlayersProfile( Dictionary<string, string> d )
	{
		d["Connection"] = "Подключение";
		d["First seen"] = "Впервые замечен";
		d["Last seen"] = "Последний визит";
		d["Sessions"] = "Сессии";
		d["Earlier names"] = "Прошлые имена";
		d["Linked accounts"] = "Связанные аккаунты";
		d["Ban-evasion score"] = "Оценка обхода бана";
		d["Anticheat flags"] = "Срабатывания античита";
		d["In force"] = "Активно";
		d["Expired"] = "Истекло";
		d["Lifted"] = "Снято";
		d["Never seen here"] = "Ранее не заходил";
		d["No actions"] = "Нет действий";
		d["No ban or gag in force."] = "Активных банов и мутов нет.";
		d["No flags."] = "Срабатываний нет.";
		d["No linked accounts."] = "Связанных аккаунтов нет.";
		d["No notes."] = "Заметок нет.";
		d["Nothing on record."] = "Записей нет.";
		d["You can't act on this player"] = "Вы не можете воздействовать на этого игрока";
		d["Loading player"] = "Загрузка игрока";
		d["Unknown player"] = "Неизвестный игрок";
	}

	static void Bans( Dictionary<string, string> d )
	{
		d["Bans and gags"] = "Баны и муты голоса";
		d["Gags"] = "Муты голоса";
		d["All"] = "Все";
		d["Kind"] = "Тип";
		d["By"] = "Выдал";
		d["When"] = "Когда";
		d["Length"] = "Срок";
		d["Time left"] = "Осталось";
		d["Permanent"] = "Навсегда";
		d["Never ends"] = "Бессрочно";
		d["Lift"] = "Снять";
		d["Lift ban"] = "Разбанить";
		d["Ungag"] = "Снять мут";
		d["Lifting…"] = "Снятие…";
		d["Reason (optional)"] = "Причина (необязательно)";
		d["Open player"] = "Открыть игрока";
		d["Show in logs"] = "Показать в журнале";
		d["Search name, Steam ID, reason or issuer"] = "Поиск по имени, Steam ID, причине или админу";
		d["No bans or gags match."] = "Совпадений среди банов и мутов нет.";
		d["No one is banned or gagged."] = "Нет забаненных или заглушённых игроков.";
		d["You can't see bans or gags."] = "У вас нет доступа к списку банов и мутов.";
	}

	static void Commands( Dictionary<string, string> d )
	{
		d["Type a command"] = "Введите команду";
		d["Type a command; Enter runs it"] = "Введите команду; Enter — выполнить";
		d["Tab completes   Enter runs   Esc closes"] = "Tab — автодополнение   Enter — выполнить   Esc — закрыть";
		d["Search commands"] = "Поиск команд";
		d["Pick a command on the left."] = "Выберите команду слева.";
		d["No command matches."] = "Подходящих команд не найдено.";
		d["No commands you can run."] = "Нет доступных вам команд.";
		d["No command starts like that."] = "Нет команд с таким началом.";
		d["Command bar key"] = "Клавиша командной строки";
		d["Optional"] = "Необязательно";
		d["For good"] = "Навсегда";
		d["Any text"] = "Любой текст";
		d["A number"] = "Число";
		d["A whole number"] = "Целое число";
		d["Name or Steam ID"] = "Имя или Steam ID";
		d["Running…"] = "Выполняется…";
		d["Done."] = "Готово.";
		d["Undone."] = "Отменено.";
		d["It didn't work."] = "Не удалось выполнить.";
	}

	static void Settings( Dictionary<string, string> d )
	{
		d["Menu"] = "Меню";
		d["Yours alone: kept on this machine."] = "Только ваши настройки: хранятся на этом ПК.";
		d["Menu key"] = "Клавиша меню";
		d["Tap it to open or close the menu. Function keys belong to the game."] = "Нажмите для открытия или закрытия меню. Клавиши F1–F12 заняты игрой.";
		d["Hold the key to peek"] = "Удержание для быстрого просмотра";
		d["Holding the menu key opens the menu until you let go."] = "Удерживайте клавишу меню, чтобы держать его открытым, пока не отпустите.";
		d["Freeze movement while open"] = "Блокировать движение при открытом меню";
		d["Off: you can still walk with the menu open."] = "Выкл.: можно ходить, пока меню открыто.";
		d["Reduce motion"] = "Уменьшить анимации";
		d["Fades instead of movement; no glows or counting."] = "Плавное появление вместо смещений; без подсветки и перелистывания чисел.";
		d["Search settings"] = "Поиск настроек";
		d["Language"] = "Язык";
		d["Default language"] = "Язык по умолчанию";
		d["Menu language for admins who have not picked their own."] = "Язык меню для администраторов, не выбравших свой.";
		d["Audit"] = "Аудит";
		d["Days of audit log kept"] = "Срок хранения журнала аудита (дни)";
		d["Ban evasion"] = "Обход банов";
		d["Days identities are kept"] = "Срок хранения профилей (дни)";
		d["Alert staff from score"] = "Порог уведомления админов";
		d["Kick from score"] = "Порог автокика";
		d["Join alerts"] = "Уведомления о входе";
		d["Alert staff about returning offenders"] = "Предупреждать о вернувшихся нарушителях";
		d["Look back days"] = "Глубина проверки (дни)";
		d["How to appeal a ban"] = "Как обжаловать бан";
	}

	static void Ranks( Dictionary<string, string> d )
	{
		d["New rank"] = "Новый ранг";
		d["Create rank"] = "Создать ранг";
		d["Delete rank"] = "Удалить ранг";
		d["Give rank"] = "Выдать ранг";
		d["Change rank"] = "Изменить ранг";
		d["Remove from rank"] = "Снять ранг";
		d["Immunity"] = "Иммунитет";
		d["Inherits"] = "Наследует";
		d["Inherit a rank"] = "Унаследовать ранг";
		d["Members"] = "Участники";
		d["Permissions"] = "Права";
		d["Limits"] = "Лимиты";
		d["Direct"] = "Личные";
		d["Check access"] = "Проверить доступ";
		d["Allow"] = "Разрешить";
		d["Allowed"] = "Разрешено";
		d["Deny"] = "Запретить";
		d["Denied"] = "Запрещено";
		d["Granted"] = "Выдано";
		d["Not granted"] = "Не выдано";
		d["No limit"] = "Без лимита";
		d["Longest ban"] = "Макс. срок бана";
		d["Longest gag"] = "Макс. срок мута";
		d["Search members"] = "Поиск участников";
		d["Search permissions"] = "Поиск прав";
	}

	static void Logs( Dictionary<string, string> d )
	{
		d["Audit log"] = "Журнал аудита";
		d["Connections"] = "Подключения";
		d["Kills"] = "Убийства";
		d["Spawns"] = "Спавны";
		d["Tools"] = "Инструменты";
		d["Actor"] = "Инициатор";
		d["Target"] = "Цель";
		d["Command"] = "Команда";
		d["Outcome"] = "Результат";
		d["Details"] = "Подробности";
		d["Range"] = "Период";
		d["Time (UTC)"] = "Время (UTC)";
		d["Any command"] = "Любая команда";
		d["Any outcome"] = "Любой результат";
		d["Last 24 hours"] = "За 24 часа";
		d["Last 7 days"] = "За 7 дней";
		d["Last 30 days"] = "За 30 дней";
		d["Everything kept"] = "За всё время";
		d["Success"] = "Успешно";
		d["Failed"] = "Ошибка";
		d["Refused"] = "Отклонено";
		d["No change"] = "Без изменений";
		d["Retention and export"] = "Хранение и экспорт";
	}

	static void Modules( Dictionary<string, string> d )
	{
		d["Module"] = "Модуль";
		d["Source"] = "Источник";
		d["Version"] = "Версия";
		d["Author"] = "Автор";
		d["Added"] = "Добавляет";
		d["Bundled"] = "Встроенный";
		d["Workshop"] = "Мастерская";
		d["Running"] = "Работает";
		d["On"] = "Вкл.";
		d["Off"] = "Выкл.";
		d["Not installed"] = "Не установлен";
		d["Needs"] = "Требует";
		d["Needed by"] = "Нужен для";
		d["Documentation"] = "Документация";
		d["Read its guide"] = "Открыть руководство";
		d["Back to all modules"] = "Назад ко всем модулям";
		d["Search modules"] = "Поиск модулей";
		d["No modules are installed"] = "Модули не установлены";
	}

	static void CAnticheat( Dictionary<string, string> d )
	{
		d["Check"] = "Проверка";
		d["Flags 24h"] = "Флаги (24 ч)";
		d["Last flag"] = "Последний флаг";
		d["Recent flags"] = "Недавние флаги";
		d["No flags yet"] = "Срабатываний пока нет";
		d["Evidence"] = "Доказательства";
		d["Options"] = "Параметры";
		d["CAnticheat options"] = "Параметры CAnticheat";
		d["Sensitivity"] = "Чувствительность";
		d["Lenient"] = "Мягкая";
		d["Standard"] = "Стандартная";
		d["Strict"] = "Строгая";
		d["Custom"] = "Своя";
		d["Action"] = "Действие";
		d["Strikes"] = "Нарушения";
		d["Dry run"] = "Тестовый режим";
		d["Silent"] = "Тихий режим";
		d["Alerts"] = "Оповещения";
		d["Advanced"] = "Расширенные";
		d["Screenshots"] = "Скриншоты";
		d["Open screenshot"] = "Открыть скриншот";
		d["Export and import"] = "Экспорт и импорт";
		d["Last 30 seconds"] = "Последние 30 секунд";
		d["Every check rests (CAnticheat off)."] = "Все проверки приостановлены (CAnticheat выключен).";
	}

	static void CAnticheatChecks( Dictionary<string, string> d )
	{
		d["Aimbot"] = "Аимбот";
		d["pSilent"] = "pSilent";
		d["Silent aim"] = "Сайлент-аим";
		d["Triggerbot"] = "Триггербот";
		d["ESP / wallhack"] = "ESP / валлхак";
		d["Ammo"] = "Боеприпасы";
		d["Impossible angles"] = "Невозможные углы";
		d["Bait player"] = "Игрок-приманка";
		d["Floods"] = "Флуд запросами";
		d["Heartbeat"] = "Пульс клиента";
		d["Honeypots"] = "Ловушки";
		d["Join floods"] = "Флуд подключениями";
		d["Lag blame"] = "Выявление лаггеров";
		d["Names"] = "Имена игроков";
		d["Shot validation"] = "Проверка выстрелов";
		d["No spread"] = "Без разброса";
		d["Visual tampering"] = "Подмена графики";
		d["Air jump"] = "Прыжок в воздухе";
		d["Cameras"] = "Камеры";
		d["Prop driving"] = "Управление пропом";
		d["Fake lag"] = "Фейк-лаг";
		d["Fly and noclip"] = "Полёт и ноуклип";
		d["Physgun and carry"] = "Физган и перенос";
		d["Ownership"] = "Владение объектами";
		d["Prop kills"] = "Убийства пропами";
		d["Spawn and dupe guard"] = "Защита спавна и дубликатов";
		d["Speed"] = "Скорость";
		d["Prop surf"] = "Проп-сёрф";
		d["Teleport"] = "Телепорт";
		d["Throw speed"] = "Скорость броска";
		d["Out of world"] = "Выход за карту";
	}

	static void PrefixesAndMaps( Dictionary<string, string> d )
	{
		d["New prefix"] = "Новый префикс";
		d["No prefix"] = "Без префикса";
		d["Tag"] = "Тег";
		d["Tag effect"] = "Эффект тега";
		d["Name effect"] = "Эффект имени";
		d["Effects"] = "Эффекты";
		d["Presets"] = "Пресеты";
		d["Preview as"] = "Предпросмотр для";
		d["Custom code"] = "Свой код";
		d["Edit the code"] = "Редактировать код";
		d["Body tag"] = "Нагрудный тег";
		d["Display"] = "Отображение";
		d["Playing now"] = "Текущая карта";
		d["Change map"] = "Сменить карту";
		d["Change the map?"] = "Сменить карту?";
		d["Restart"] = "Перезапустить";
		d["Restart the map?"] = "Перезапустить карту?";
		d["Browse"] = "Обзор";
		d["Favourites"] = "Избранное";
		d["Recent"] = "Недавние";
		d["Popular"] = "Популярные";
		d["Trending"] = "В тренде";
		d["Newest"] = "Новые";
		d["Search sbox.game's maps"] = "Поиск карт на sbox.game";
	}

	static void Common( Dictionary<string, string> d )
	{
		d["Loading"] = "Загрузка";
		d["Loading…"] = "Загрузка…";
		d["Saving"] = "Сохранение";
		d["Saved"] = "Сохранено";
		d["Working…"] = "Выполняется…";
		d["Asking the server"] = "Запрос к серверу";
		d["None"] = "Нет";
		d["Nothing"] = "Ничего";
		d["Nothing matches"] = "Ничего не найдено";
		d["Nothing here yet"] = "Здесь пока пусто";
		d["No results"] = "Нет результатов";
		d["No players found"] = "Игроки не найдены";
		d["Previous page"] = "Предыдущая страница";
		d["Next page"] = "Следующая страница";
		d["Type to filter"] = "Введите для фильтрации";
		d["Warning"] = "Предупреждение";
		d["VANISHED"] = "НЕВИДИМ";
		d["Press a key"] = "Нажмите клавишу";
		d["Language set to {0}."] = "Язык изменён на {0}.";
		d["Language reset to server default ({0})."] = "Язык сброшен на значение сервера ({0}).";
		d["Current language: {0} ({1}). Supported: {2}."] = "Текущий язык: {0} ({1}). Доступные: {2}.";
		d["{0} of {1}"] = "{0} из {1}";
	}
}
