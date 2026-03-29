using OrderProcessor.Core.Config;
using OrderProcessor.Core.Domain;
using OrderProcessor.Core.Guards;

namespace OrderProcessor.Core.Machine;

public class OrderStateMachine
{
    private readonly StateMachineConfig _config;
    private readonly GuardRegistry _guardRegistry;

    public OrderStateMachine(StateMachineConfig config, GuardRegistry guardRegistry)
    {
        Validate(config, guardRegistry);
        _config = config;
        _guardRegistry = guardRegistry;
    }

    /// Kernmethode: wechselt in den nächsten gültigen Status, falls möglich.
    public bool TryAdvance(AuslagerAuftrag auftrag, out string? newState)
    {
        var transition = FindValidTransition(auftrag);

        if (transition is null)
        {
            newState = null;
            return false;
        }

        newState = transition.To;
        return true;
    }

    /// Vorschau: Wohin würde gewechselt — ohne tatsächlichen Statuswechsel.
    public string? PeekNextState(AuslagerAuftrag auftrag) =>
        FindValidTransition(auftrag)?.To;

    /// Gibt die Namen aller Guards zurück, die aktuell einen Übergang blockieren.
    public IEnumerable<string> GetBlockingGuards(AuslagerAuftrag auftrag) =>
        _config.Transitions
            .Where(t => t.From == auftrag.CurrentState)
            .SelectMany(t => t.Guards ?? [])
            .Where(g => !_guardRegistry.EvaluateSingle(g, auftrag))
            .Select(g => g.Name)
            .Distinct();

    public bool IsFinalState(string state) =>
        _config.States.FirstOrDefault(s => s.Id == state)?.IsFinal ?? false;

    public string GetInitialState() =>
        _config.States.Single(s => s.IsInitial).Id;

    public IEnumerable<string> GetAllStates() =>
        _config.States.Select(s => s.Id);

    private TransitionConfig? FindValidTransition(AuslagerAuftrag auftrag) =>
        _config.Transitions
            .Where(t => t.From == auftrag.CurrentState)
            .OrderBy(t => t.Priority)
            .FirstOrDefault(t => _guardRegistry.EvaluateAll(t.Guards, auftrag));

    private static void Validate(StateMachineConfig config, GuardRegistry guardRegistry)
    {
        var stateIds = config.States.Select(s => s.Id).ToHashSet();
        var initialCount = config.States.Count(s => s.IsInitial);

        if (initialCount != 1)
            throw new ArgumentException(
                $"Genau ein Initialstatus wird benötigt, gefunden: {initialCount}.");

        foreach (var t in config.Transitions)
        {
            if (!stateIds.Contains(t.From))
                throw new ArgumentException(
                    $"Transition verweist auf unbekannten Status '{t.From}'.");
            if (!stateIds.Contains(t.To))
                throw new ArgumentException(
                    $"Transition verweist auf unbekannten Status '{t.To}'.");
        }

        // Prüfen ob alle referenzierten Guards registriert sind
        var missingGuards = config.Transitions
            .SelectMany(t => t.Guards ?? [])
            .Select(g => g.Name)
            .Distinct()
            .Except(guardRegistry.RegisteredGuards)
            .ToList();

        if (missingGuards.Count > 0)
            throw new InvalidOperationException(
                $"Nicht registrierte Guards in der Konfiguration: {string.Join(", ", missingGuards)}");
    }
}
