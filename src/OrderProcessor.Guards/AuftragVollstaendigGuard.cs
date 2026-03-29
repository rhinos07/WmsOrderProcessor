using OrderProcessor.Core.Domain;
using OrderProcessor.Core.Guards;

namespace OrderProcessor.Guards;

/// Guard: Auftrag hat mindestens eine Position und einen Ziellagerplatz.
public class AuftragVollstaendigGuard : ITransitionGuard
{
    public string Name => "AuftragVollstaendig";

    public bool Evaluate(AuslagerAuftrag auftrag, IReadOnlyDictionary<string, string> parameters) =>
        auftrag.Positionen.Count > 0 && auftrag.ZielLagerplatz is not null;
}
