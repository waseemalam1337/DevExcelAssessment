using DTOs.SettlementDtos;

namespace Services.SettlementServices;

public interface ISettlementHistoryStore
{
    void Add(SettlementHistoryEntryDto entry);

    IReadOnlyList<SettlementHistoryEntryDto> GetAll();
}

public class InMemorySettlementHistoryStore : ISettlementHistoryStore
{
    private readonly List<SettlementHistoryEntryDto> _entries = new();
    private readonly object _lock = new();

    public void Add(SettlementHistoryEntryDto entry)
    {
        lock (_lock)
        {
            _entries.Insert(0, entry);
        }
    }

    public IReadOnlyList<SettlementHistoryEntryDto> GetAll()
    {
        lock (_lock)
        {
            return _entries.ToList();
        }
    }
}
