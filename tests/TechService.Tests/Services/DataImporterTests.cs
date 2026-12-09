using TechService.Core.Services;
using TechService.Models;

namespace TechService.Tests.Services;

public class DataImporterTests
{
    private string _tempDir = string.Empty;

    [SetUp]
    public void SetUp()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "techservice-tests-" + Guid.NewGuid());
        Directory.CreateDirectory(_tempDir);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    [Test]
    public void ImportTickets_RawTicketsFile_Returns15ValidAndLogs5Errors()
    {
        string input = Path.Combine(TestContext.CurrentContext.TestDirectory, "Data", "raw_tickets.txt");
        string log = Path.Combine(_tempDir, "errors.log");

        List<RepairTicket> tickets = new DataImporter().ImportTickets(input, log);
        string[] errorLines = File.ReadAllLines(log);

        Assert.That(tickets, Has.Count.EqualTo(15));
        Assert.That(errorLines, Has.Length.EqualTo(5));
        Assert.That(errorLines, Has.All.StartWith("[Ред "));
    }

    [Test]
    public void ImportTickets_ValidLine_ParsesAllFields()
    {
        string input = WriteInput("Иван Петров;0888123456;ivan.petrov@abv.bg;Lenovo ThinkPad T14;SN-2026-8492;Не зарежда батерията;High");

        List<RepairTicket> tickets = new DataImporter().ImportTickets(input, Path.Combine(_tempDir, "errors.log"));

        Assert.That(tickets, Has.Count.EqualTo(1));
        RepairTicket t = tickets[0];
        Assert.Multiple(() =>
        {
            Assert.That(t.Client.FullName, Is.EqualTo("Иван Петров"));
            Assert.That(t.Client.Phone, Is.EqualTo("0888123456"));
            Assert.That(t.DeviceModel, Is.EqualTo("Lenovo ThinkPad T14"));
            Assert.That(t.SerialNumber, Is.EqualTo("SN-2026-8492"));
            Assert.That(t.Priority, Is.EqualTo(TicketPriority.High));
            Assert.That(t.Status, Is.EqualTo(TicketStatus.Pending));
        });
    }

    [TestCase("Иван Петров;0888123456;ivan@abv.bg;Lenovo;SN-2026-8492;Проблем", "колони")]
    [TestCase("Иван Петров;0888123456;ivan@abv;Lenovo;SN-2026-8492;Проблем;High", "имейл")]
    [TestCase("Иван Петров;0812345678;ivan@abv.bg;Lenovo;SN-2026-8492;Проблем;High", "телефон")]
    [TestCase("Иван Петров;0888123456;ivan@abv.bg;Lenovo;SN-2025-8492;Проблем;High", "сериен номер")]
    [TestCase("Иван Петров;0888123456;ivan@abv.bg;Lenovo;SN-2026-8492;Проблем;Critical", "приоритет")]
    [TestCase("Иван Петров;0888123456;ivan@abv.bg;Lenovo;SN-2026-8492;Проблем;2", "приоритет")]
    public void ImportTickets_InvalidLine_IsSkippedAndLogged(string line, string expectedReason)
    {
        string input = WriteInput(line);
        string log = Path.Combine(_tempDir, "errors.log");

        List<RepairTicket> tickets = new DataImporter().ImportTickets(input, log);
        string logText = File.ReadAllText(log);

        Assert.That(tickets, Is.Empty);
        Assert.That(logText, Does.StartWith("[Ред 1] Грешка: "));
        Assert.That(logText, Does.Contain(expectedReason));
        Assert.That(logText, Does.Contain("| Данни: " + line));
    }

    private string WriteInput(string content)
    {
        string path = Path.Combine(_tempDir, "input.txt");
        File.WriteAllText(path, content);
        return path;
    }
}
