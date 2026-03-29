using OrderProcessor.Core.Machine;

namespace OrderProcessor.Core.Domain;

public class AuslagerAuftrag
{
    public Guid Id { get; } = Guid.NewGuid();
    public string AuftragNummer { get; }
    public string CurrentState { get; private set; }
    public string? ZielLagerplatz { get; set; }
    public bool SperreMerkmal { get; set; }
    public bool EmpfangsbestaetigungVorhanden { get; set; }
    public bool VersandbereitschaftBestaetigt { get; set; }

    public List<AuftragPosition> Positionen { get; } = [];
    public List<StatusHistoryEntry> History { get; } = [];

    private readonly OrderStateMachine _machine;

    public AuslagerAuftrag(string auftragNummer, OrderStateMachine machine)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(auftragNummer);
        AuftragNummer = auftragNummer;
        _machine = machine;
        CurrentState = machine.GetInitialState();
        History.Add(new StatusHistoryEntry(CurrentState, DateTime.UtcNow, "Auftrag angelegt"));
    }

    public bool TryAdvance(string? comment = null)
    {
        if (!_machine.TryAdvance(this, out var newState))
            return false;

        History.Add(new StatusHistoryEntry(newState!, DateTime.UtcNow, comment));
        CurrentState = newState!;
        return true;
    }

    public string? PeekNextState() => _machine.PeekNextState(this);

    public IEnumerable<string> GetBlockingGuards() => _machine.GetBlockingGuards(this);

    public bool IsCompleted => _machine.IsFinalState(CurrentState);

    public void AddPosition(string artikelNummer, int menge) =>
        Positionen.Add(new AuftragPosition(artikelNummer, menge));
}
