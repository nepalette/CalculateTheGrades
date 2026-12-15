using System.ComponentModel;
using System.Globalization;
using StudyProgress.Core.Models;

namespace StudyProgress.AndroidApp.Services;

public sealed class LocalizationService : INotifyPropertyChanged
{
    private AppLanguage _currentLanguage = AppLanguage.Russian;

    private static readonly Dictionary<AppLanguage, Dictionary<string, string>> Translations = new()
    {
        [AppLanguage.Russian] = new()
        {
            ["Goal"] = "Цель",
            ["AverageGrade"] = "Ср. балл",
            ["Result"] = "Результат",
            ["Days"] = "Дней",
            ["Subjects"] = "Предметы",
            ["SwipeHint"] = "Потяните влево, чтобы удалить или\u00A0архивировать",
            ["ToArchive"] = "В архив",
            ["Delete"] = "Удалить",
            ["Undo"] = "Вернуть",
            ["SubjectsDeleted"] = "Вы удалили предметы",
            ["NewSubject"] = "Новый предмет",
            ["EditSubject"] = "Изменить предмет",
            ["SubjectName"] = "Название предмета",
            ["Teacher"] = "Преподаватель",
            ["SetGoal"] = "Установить цель:",
            ["Save"] = "Сохранить",
            ["Cancel"] = "Отмена",
            ["SelectGoal"] = "Выберите свою цель",
            ["Archive"] = "Архив",
            ["ArchiveTo"] = "Архивировать в...",
            ["Statistics"] = "Статистика",
            ["BestSubject"] = "Лучший предмет:",
            ["WorstSubject"] = "Худший предмет:",
            ["MyGrades"] = "Мои оценки",
            ["CurrentGrades"] = "Текущие оценки",
            ["Works"] = "Работы",
            ["Grade"] = "Оценка",
            ["MyAssistant"] = "Мои помощник",
            ["TypeMessage"] = "Введите сообщение",
            ["Settings"] = "Настройки",
            ["GradingSystem"] = "Система оценивания",
            ["DecimalPlaces"] = "Знаки после запятой",
            ["RoundPerSubject"] = "Округлять средний балл по\u00A0каждому предмету",
            ["Theme"] = "Тема",
            ["SubjectIndicator"] = "Индикатор предмета",
            ["Language"] = "Язык",
            ["ContactDeveloper"] = "Связь с\u00A0разработчицей"
        },
        [AppLanguage.Belarusian] = new()
        {
            ["Goal"] = "Мэта",
            ["AverageGrade"] = "Сяр. бал",
            ["Result"] = "Вынік",
            ["Days"] = "Дзён",
            ["Subjects"] = "Прадметы",
            ["SwipeHint"] = "Пацягніце ўлева, каб\u00A0выдаліць або\u00A0архіваваць",
            ["ToArchive"] = "У архіў",
            ["Delete"] = "Выдаліць",
            ["Undo"] = "Вярнуць",
            ["SubjectsDeleted"] = "Вы выдалілі прадметы",
            ["NewSubject"] = "Новы прадмет",
            ["EditSubject"] = "Змяніць прадмет",
            ["SubjectName"] = "Назва прадмета",
            ["Teacher"] = "Выкладчык",
            ["SetGoal"] = "Устанавіць мэту:",
            ["Save"] = "Захаваць",
            ["Cancel"] = "Адмена",
            ["SelectGoal"] = "Выберыце сваю мэту",
            ["Archive"] = "Архіў",
            ["ArchiveTo"] = "Архіваваць у...",
            ["Statistics"] = "Статыстыка",
            ["BestSubject"] = "Лепшы прадмет:",
            ["WorstSubject"] = "Горшы прадмет:",
            ["MyGrades"] = "Мае адзнакі",
            ["CurrentGrades"] = "Бягучыя адзнакі",
            ["Works"] = "Работы",
            ["Grade"] = "Адзнака",
            ["MyAssistant"] = "Мой памочнік",
            ["TypeMessage"] = "Увядзіце паведамленне",
            ["Settings"] = "Налады",
            ["GradingSystem"] = "Сістэма ацэньвання",
            ["DecimalPlaces"] = "Знакі пасля коскі",
            ["RoundPerSubject"] = "Акругляць сярэдні бал па\u00A0кожным прадмеце",
            ["Theme"] = "Тэма",
            ["SubjectIndicator"] = "Індыкатар прадмета",
            ["Language"] = "Мова",
            ["ContactDeveloper"] = "Сувязь з\u00A0распрацоўшчыцай"
        },
        [AppLanguage.English] = new()
        {
            ["Goal"] = "Goal",
            ["AverageGrade"] = "Average",
            ["Result"] = "Result",
            ["Days"] = "Days",
            ["Subjects"] = "Subjects",
            ["SwipeHint"] = "Swipe left to\u00A0delete or\u00A0archive",
            ["ToArchive"] = "Archive",
            ["Delete"] = "Delete",
            ["Undo"] = "Undo",
            ["SubjectsDeleted"] = "Subjects deleted",
            ["NewSubject"] = "New subject",
            ["EditSubject"] = "Edit subject",
            ["SubjectName"] = "Subject name",
            ["Teacher"] = "Teacher",
            ["SetGoal"] = "Set goal:",
            ["Save"] = "Save",
            ["Cancel"] = "Cancel",
            ["SelectGoal"] = "Choose your goal",
            ["Archive"] = "Archive",
            ["ArchiveTo"] = "Archive to...",
            ["Statistics"] = "Statistics",
            ["BestSubject"] = "Best subject:",
            ["WorstSubject"] = "Worst subject:",
            ["MyGrades"] = "My grades",
            ["CurrentGrades"] = "Current grades",
            ["Works"] = "Works",
            ["Grade"] = "Grade",
            ["MyAssistant"] = "My assistant",
            ["TypeMessage"] = "Type a\u00A0message",
            ["Settings"] = "Settings",
            ["GradingSystem"] = "Grading scale",
            ["DecimalPlaces"] = "Decimal places",
            ["RoundPerSubject"] = "Round average per\u00A0subject",
            ["Theme"] = "Theme",
            ["SubjectIndicator"] = "Subject indicator",
            ["Language"] = "Language",
            ["ContactDeveloper"] = "Contact developer"
        }
    };

    public event PropertyChangedEventHandler? PropertyChanged;

    public AppLanguage CurrentLanguage
    {
        get => _currentLanguage;
        set
        {
            if (_currentLanguage == value)
                return;

            _currentLanguage = value;
            ApplyCulture(value);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentLanguage)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
        }
    }

    public string this[string key] =>
        Translations.TryGetValue(_currentLanguage, out var dict) && dict.TryGetValue(key, out var val)
            ? val
            : key;

    private static void ApplyCulture(AppLanguage language)
    {
        string cultureCode = language switch
        {
            AppLanguage.Belarusian => "be-BY",
            AppLanguage.English => "en-US",
            _ => "ru-RU"
        };

        var culture = new CultureInfo(cultureCode);
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
    }
}