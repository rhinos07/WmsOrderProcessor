namespace OrderProcessor.Core.Domain;

public class AuftragPosition
{
    public string ArtikelNummer { get; }
    public int Menge { get; }
    public bool IsKommissioniert { get; private set; }

    public AuftragPosition(string artikelNummer, int menge)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(artikelNummer);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(menge);

        ArtikelNummer = artikelNummer;
        Menge = menge;
    }

    public void Kommissionieren() => IsKommissioniert = true;

    public override string ToString() =>
        $"{ArtikelNummer} x{Menge} [{(IsKommissioniert ? "OK" : "offen")}]";
}
