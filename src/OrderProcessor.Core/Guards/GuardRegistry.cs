using OrderProcessor.Core.Config;
using OrderProcessor.Core.Domain;

namespace OrderProcessor.Core.Guards;

public class GuardRegistry
{
    private readonly Dictionary<string, ITransitionGuard> _guards = new();

    public void Register(ITransitionGuard guard)
    {
        _guards[guard.Name] = guard;
        Console.WriteLine($"  [Guard] Registriert: {guard.Name}");
    }

    public IReadOnlyCollection<string> RegisteredGuards => _guards.Keys.ToList();

    public bool EvaluateAll(IEnumerable<GuardRef>? guards, AuslagerAuftrag auftrag)
    {
        if (guards is null) return true;
        return guards.All(g => EvaluateSingle(g, auftrag));
    }

    public bool EvaluateSingle(GuardRef guardRef, AuslagerAuftrag auftrag)
    {
        if (!_guards.TryGetValue(guardRef.Name, out var guard))
            throw new InvalidOperationException(
                $"Guard '{guardRef.Name}' ist nicht registriert. Plugin geladen?");

        return guard.Evaluate(auftrag, guardRef.Parameters ?? new Dictionary<string, string>());
    }
}
