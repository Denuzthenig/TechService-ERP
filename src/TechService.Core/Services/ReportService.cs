using TechService.Models;

namespace TechService.Core.Services;

/// <summary>
/// Аналитични бизнес справки за заявките и склада с резервни части.
/// </summary>
public class ReportService
{
    private readonly List<RepairTicket> _tickets;
    private readonly List<SparePart> _parts;

    public ReportService(IEnumerable<RepairTicket> tickets, IEnumerable<SparePart> parts)
    {
        if (tickets == null)
        {
            throw new ArgumentException("Списъкът със заявки е задължителен.", nameof(tickets));
        }

        if (parts == null)
        {
            throw new ArgumentException("Списъкът с части е задължителен.", nameof(parts));
        }

        _tickets = tickets.ToList();
        _parts = parts.ToList();
    }

    /// <summary>Връща топ N най-скъпи части, които са налични на склад.</summary>
    public List<SparePart> GetTopExpensiveParts(int count = 5)
    {
        if (count <= 0)
        {
            throw new ArgumentException("Броят трябва да е по-голям от 0.", nameof(count));
        }

        return _parts
            .Where(p => p.Quantity > 0)
            .OrderByDescending(p => p.Price)
            .ThenBy(p => p.Name)
            .Take(count)
            .ToList();
    }

    /// <summary>Обща стойност на склада (Price * Quantity) по категории.</summary>
    public Dictionary<string, decimal> GetInventoryValueByCategory()
    {
        return _parts
            .GroupBy(p => p.Category)
            .ToDictionary(
                g => g.Key,
                g => g.Sum(p => p.Price * p.Quantity));
    }

    /// <summary>Брой заявки за всеки статус (статусите без заявки са с 0).</summary>
    public Dictionary<TicketStatus, int> GetTicketCountByStatus()
    {
        var result = new Dictionary<TicketStatus, int>();

        foreach (TicketStatus status in Enum.GetValues<TicketStatus>())
        {
            result[status] = 0;
        }

        foreach (var group in _tickets.GroupBy(t => t.Status))
        {
            result[group.Key] = group.Count();
        }

        return result;
    }

    /// <summary>Уникални имейли на клиенти с повече от 1 заявка.</summary>
    public HashSet<string> GetLoyalClientEmails()
    {
        var emails = _tickets
            .GroupBy(t => t.Client.Email, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key);

        return new HashSet<string>(emails, StringComparer.OrdinalIgnoreCase);
    }
}
