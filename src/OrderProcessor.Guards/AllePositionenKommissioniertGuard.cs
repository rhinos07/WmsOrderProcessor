using OrderProcessor.Core.Domain;
using OrderProcessor.Core.Guards;

namespace OrderProcessor.Guards;

/// Guard: Alle Positionen des Auftrags sind kommissioniert.
public class AllePositionenKommissioniertGuard : ITransitionGuard
{
    public string Name => "AllePositionenKommissioniert";

    public bool Evaluate(AuslagerAuftrag auftrag, IReadOnlyDictionary<string, string> parameters) =>
        auftrag.Positionen.Count > 0 && auftrag.Positionen.All(p => p.IsKommissioniert);
}
