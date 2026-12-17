using TechService.Core.Services;
using TechService.Models;

namespace TechService.Tests.Services;

public class ReportServiceTests
{
    private List<SparePart> _parts = new();
    private List<RepairTicket> _tickets = new();

    [SetUp]
    public void SetUp()
    {
        _parts = new List<SparePart>
        {
            new(1, "RAM 16GB", "RAM", 80m, 10),
            new(2, "RAM 32GB", "RAM", 150m, 2),
            new(3, "SSD 1TB", "SSD", 120m, 5),
            new(4, "Display 15.6\"", "Display", 250m, 3),
            new(5, "Display 14\"", "Display", 300m, 0),
            new(6, "Battery 56Wh", "Battery", 90m, 4),
        };

        var ivan = new Client(1, "Иван Петров", "0888123456", "ivan@abv.bg");
        var ivanAgain = new Client(2, "Иван Петров", "0888123456", "IVAN@abv.bg");
        var maria = new Client(3, "Мария Георгиева", "0899765432", "maria@gmail.com");
        var georgi = new Client(4, "Георги Иванов", "0877112233", "georgi@mail.bg");

        _tickets = new List<RepairTicket>
        {
            new(1, ivan, "Lenovo T14", "SN-2026-0001", "Не зарежда"),
            new(2, ivanAgain, "HP 840", "SN-2026-0002", "Счупен екран"),
            new(3, maria, "Dell XPS", "SN-2026-0003", "Прегрява"),
            new(4, maria, "Asus Zen", "SN-2026-0004", "Клавиатура"),
            new(5, georgi, "Acer 5", "SN-2026-0005", "Бавен"),
        };

        _tickets[2].ChangeStatus(TicketStatus.InProgress);
        _tickets[3].ChangeStatus(TicketStatus.Completed);
        _tickets[4].ChangeStatus(TicketStatus.Completed);
    }

    [Test]
    public void GetTopExpensiveParts_ReturnsMostExpensiveInStock()
    {
        var service = new ReportService(_tickets, _parts);

        List<SparePart> top = service.GetTopExpensiveParts(3);

        // "Display 14\"" (300) е изключен, защото няма наличност.
        Assert.That(top.Select(p => p.Id), Is.EqualTo(new[] { 4, 2, 3 }));
    }

    [Test]
    public void GetTopExpensiveParts_InvalidCount_Throws()
    {
        var service = new ReportService(_tickets, _parts);

        Assert.Throws<ArgumentException>(() => service.GetTopExpensiveParts(0));
    }

    [Test]
    public void GetInventoryValueByCategory_SumsPriceTimesQuantity()
    {
        var service = new ReportService(_tickets, _parts);

        Dictionary<string, decimal> values = service.GetInventoryValueByCategory();

        Assert.Multiple(() =>
        {
            Assert.That(values["RAM"], Is.EqualTo(80m * 10 + 150m * 2));
            Assert.That(values["SSD"], Is.EqualTo(600m));
            Assert.That(values["Display"], Is.EqualTo(750m));
            Assert.That(values["Battery"], Is.EqualTo(360m));
            Assert.That(values, Has.Count.EqualTo(4));
        });
    }

    [Test]
    public void GetTicketCountByStatus_CountsEveryStatus()
    {
        var service = new ReportService(_tickets, _parts);

        Dictionary<TicketStatus, int> counts = service.GetTicketCountByStatus();

        Assert.Multiple(() =>
        {
            Assert.That(counts[TicketStatus.Pending], Is.EqualTo(2));
            Assert.That(counts[TicketStatus.InProgress], Is.EqualTo(1));
            Assert.That(counts[TicketStatus.Completed], Is.EqualTo(2));
            Assert.That(counts[TicketStatus.Cancelled], Is.EqualTo(0));
        });
    }

    [Test]
    public void GetLoyalClientEmails_ReturnsClientsWithMoreThanOneTicket()
    {
        var service = new ReportService(_tickets, _parts);

        HashSet<string> emails = service.GetLoyalClientEmails();

        Assert.That(emails, Has.Count.EqualTo(2));
        Assert.That(emails.Contains("ivan@abv.bg"), Is.True);
        Assert.That(emails.Contains("maria@gmail.com"), Is.True);
        Assert.That(emails.Contains("georgi@mail.bg"), Is.False);
    }

    [Test]
    public void Constructor_NullArguments_Throws()
    {
        Assert.Throws<ArgumentException>(() => new ReportService(null!, _parts));
        Assert.Throws<ArgumentException>(() => new ReportService(_tickets, null!));
    }
}
