using System.Globalization;
using System.Text.RegularExpressions;
using StudyProgress.Core.Models;

namespace StudyProgress.Core.Services;

public sealed partial class InputValidationService
{
    // Допускаем буквы (кириллица, латиница, беларуская), цифры, пробелы, дефис, точку, запятую, слэш и скобки
    [GeneratedRegex(@"^[\p{L}\d\s\-\.\(\),/]{1,80}$")]
    private static partial Regex TitleOrNameRegex();

    // Поддержка целых и дробных чисел с точкой или запятой (например: 9, 9.5, 8,4)
    [GeneratedRegex(@"^\d{1,2}([.,]\d{1,2})?$")]
    private static partial Regex GradeNumberRegex();

    // Поиск повторяющихся пробельных символов для очистки текста
    [GeneratedRegex(@"\s+")]
    private static partial Regex MultipleWhitespaceRegex();

    public bool IsValidSubjectName(string? name) =>
        !string.IsNullOrWhiteSpace(name) && TitleOrNameRegex().IsMatch(name.Trim());

    public bool IsValidTeacherName(string? teacher) =>
        string.IsNullOrWhiteSpace(teacher) || TitleOrNameRegex().IsMatch(teacher.Trim());

    public bool IsValidSemesterTitle(string? title) =>
        !string.IsNullOrWhiteSpace(title) && TitleOrNameRegex().IsMatch(title.Trim());

    public bool TryParseGrade(string? input, GradingScale scale, out double grade)
    {
        grade = 0;
        if (string.IsNullOrWhiteSpace(input))
            return false;

        string normalized = input.Trim().Replace(',', '.');
        if (!GradeNumberRegex().IsMatch(normalized))
            return false;

        if (!double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed))
            return false;

        double maxGrade = (double)scale;
        if (parsed < 1.0 || parsed > maxGrade)
            return false;

        grade = parsed;
        return true;
    }

    public string NormalizeLabel(string? label) =>
        string.IsNullOrWhiteSpace(label)
            ? string.Empty
            : MultipleWhitespaceRegex().Replace(label.Trim(), " ");
}