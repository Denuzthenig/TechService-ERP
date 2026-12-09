using System.Text;
using System.Text.RegularExpressions;
using TechService.Models;

namespace TechService.Core.Services;

/// <summary>
/// Импортира заявки за ремонт от текстов файл, като пропуска и записва в лог невалидните редове.
/// Формат на реда: Име;Телефон;Имейл;МоделУстройство;СериенНомер;Проблем;Приоритет
/// </summary>
public class DataImporter
{
    private const int ExpectedColumns = 7;

    private static readonly Regex EmailRegex =
        new(@"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$", RegexOptions.Compiled);

    private static readonly Regex PhoneRegex =
        new(@"^(\+359|0)[89][7-9][0-9]{7}$", RegexOptions.Compiled);

    private static readonly Regex SerialRegex =
        new(@"^SN-2026-\d{4}$", RegexOptions.Compiled);

    public List<RepairTicket> ImportTickets(string inputFilePath, string errorLogPath)
    {
        if (string.IsNullOrWhiteSpace(inputFilePath))
        {
            throw new ArgumentException("Пътят до входния файл не може да е празен.", nameof(inputFilePath));
        }

        if (string.IsNullOrWhiteSpace(errorLogPath))
        {
            throw new ArgumentException("Пътят до лог файла не може да е празен.", nameof(errorLogPath));
        }

        if (!File.Exists(inputFilePath))
        {
            throw new FileNotFoundException("Входният файл не е намерен.", inputFilePath);
        }

        var tickets = new List<RepairTicket>();
        var errors = new StringBuilder();
        int lineNumber = 0;
        int nextId = 1;

        foreach (string line in File.ReadLines(inputFilePath, Encoding.UTF8))
        {
            lineNumber++;

            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            string[] parts = line.Split(';');

            if (parts.Length != ExpectedColumns)
            {
                LogError(errors, lineNumber,
                    $"Очаквани са {ExpectedColumns} колони, а са намерени {parts.Length}", line);
                continue;
            }

            string fullName = parts[0].Trim();
            string phone = parts[1].Trim();
            string email = parts[2].Trim();
            string deviceModel = parts[3].Trim();
            string serialNumber = parts[4].Trim();
            string problem = parts[5].Trim();
            string priorityText = parts[6].Trim();

            string? validationError = Validate(phone, email, serialNumber, priorityText, out TicketPriority priority);
            if (validationError != null)
            {
                LogError(errors, lineNumber, validationError, line);
                continue;
            }

            try
            {
                var client = new Client(nextId, fullName, phone, email);
                var ticket = new RepairTicket(nextId, client, deviceModel, serialNumber, problem, priority);
                tickets.Add(ticket);
                nextId++;
            }
            catch (ArgumentException ex)
            {
                LogError(errors, lineNumber, ex.Message, line);
            }
        }

        string? logDirectory = Path.GetDirectoryName(Path.GetFullPath(errorLogPath));
        if (!string.IsNullOrEmpty(logDirectory))
        {
            Directory.CreateDirectory(logDirectory);
        }

        File.WriteAllText(errorLogPath, errors.ToString(), Encoding.UTF8);

        return tickets;
    }

    private static string? Validate(
        string phone,
        string email,
        string serialNumber,
        string priorityText,
        out TicketPriority priority)
    {
        priority = TicketPriority.Medium;

        if (!PhoneRegex.IsMatch(phone))
        {
            return $"Невалиден телефон '{phone}'";
        }

        if (!EmailRegex.IsMatch(email))
        {
            return $"Невалиден имейл '{email}'";
        }

        if (!SerialRegex.IsMatch(serialNumber))
        {
            return $"Невалиден сериен номер '{serialNumber}'";
        }

        // Приемаме само имената от enum-а (Low, Medium, High, Urgent), не и числа като "2".
        bool isName = priorityText.Length > 0 && char.IsLetter(priorityText[0]);
        if (!isName || !Enum.TryParse(priorityText, ignoreCase: true, out priority) || !Enum.IsDefined(priority))
        {
            return $"Невалиден приоритет '{priorityText}'";
        }

        return null;
    }

    private static void LogError(StringBuilder errors, int lineNumber, string reason, string line)
    {
        errors.AppendLine($"[Ред {lineNumber}] Грешка: {reason} | Данни: {line}");
    }
}
