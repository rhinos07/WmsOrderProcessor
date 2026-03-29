using OrderProcessor.Core.Domain;
using OrderProcessor.Core.Guards;

namespace OrderProcessor.Guards;

/// Guard: Die Gesamtmenge aller Positionen erreicht die konfigurierte Mindestmenge.
/// Parameter: "minMenge" (Standard: 1)
public class MindestmengeErreichtGuard : ITransitionGuard
{
    public string Name => "MindestmengeErreicht";

    public bool Evaluate(AuslagerAuftrag auftrag, IReadOnlyDictionary<string, string> parameters)
    {
        var min = int.Parse(parameters.GetValueOrDefault("minMenge", "1"));
        return auftrag.Positionen.Sum(p => p.Menge) >= min;
    }
}
