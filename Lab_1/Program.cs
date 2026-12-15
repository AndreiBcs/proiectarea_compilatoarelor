using System.Text;
using System.Text.Json;

namespace Lab_1;

public class Gramatica
{
    public const string SirVid = "λ";
    public const string Sfarsit = "$";

    public List<string> Neterminale { get; init; } = new();
    public List<string> Terminale { get; init; } = new();
    public string Start { get; init; } = "";
    public Dictionary<string, List<string>> Productii { get; init; } = new();

    public static Gramatica CitesteDinFisier(string? cale = null)
    {
        cale ??= Path.Combine(AppContext.BaseDirectory, "Data", "gramatica.in.json");
        var gramatica = JsonSerializer.Deserialize<Gramatica>(File.ReadAllText(cale))
            ?? throw new FormatException("Fisierul nu contine o gramatica.");
        gramatica.Valideaza();
        return gramatica;
    }

    private void Valideaza()
    {
        if (Neterminale is null || Terminale is null || Productii is null || !Neterminale.Contains(Start))
            throw new FormatException("Gramatica sau simbolul de start este invalid.");

        var simboluri = Neterminale.Concat(Terminale).ToArray();
        if (simboluri.Any(s => string.IsNullOrEmpty(s) || s.Any(char.IsWhiteSpace) || s is SirVid or Sfarsit)
            || simboluri.Distinct().Count() != simboluri.Length)
            throw new FormatException("Simbolurile trebuie sa fie distincte, fara spatii. λ si $ sunt rezervate.");

        foreach (var (stanga, alternative) in Productii)
        {
            if (!Neterminale.Contains(stanga) || alternative is null)
                throw new FormatException($"Productii invalide pentru '{stanga}'.");
        }
    }

    public static List<string> SeparaSimboluri(string text, IEnumerable<string> simboluri)
    {
        var vocabular = simboluri.OrderByDescending(s => s.Length).ToArray();
        List<string> rezultat = [];
        foreach (var fragment in text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            for (var pozitie = 0; pozitie < fragment.Length;)
            {
                var simbol = vocabular.FirstOrDefault(s =>
                    fragment.AsSpan(pozitie).StartsWith(s, StringComparison.Ordinal))
                    ?? throw new FormatException($"Simbol necunoscut in '{fragment[pozitie..]}'.");
                rezultat.Add(simbol);
                pozitie += simbol.Length;
            }
        }
        return rezultat;
    }

    public override string ToString()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Neterminale: {string.Join(", ", Neterminale)}");
        sb.AppendLine($"Terminale: {string.Join(", ", Terminale)}");
        sb.AppendLine($"Start: {Start}");
        sb.AppendLine("Productii: ");

        foreach (var kvp in Productii)
        {
            sb.AppendLine($"{kvp.Key} -> {string.Join(" | ", kvp.Value)}");
        }
    
        return sb.ToString();
    }
}

internal enum TipDerivare
{
    ExtremStanga,
    ExtremDreapta
}

internal class Program
{
    private const string DataInPath = "Data/gramatica.in.json";
    private const int LungimeMaxSir = 60;
    private const int NumarSiruri = 10;
    
    private static void Main()
    {
        var gramatica = Gramatica.CitesteDinFisier(DataInPath);
        
        Console.WriteLine(gramatica + "\n\nApasa S pentru derivare extrem stanga; D pentru derivare extrem dreapta.");

        var tipDerivare = CitesteTipDerivare();

        Console.WriteLine("\n\nSiruri generate:\n");

        for (var i = 0; i < NumarSiruri; i++)
        {
            Console.WriteLine(Deriveaza(gramatica, tipDerivare));
        }
    }
    
    private static TipDerivare CitesteTipDerivare()
    {
        while (true)
        {
            var tasta = Console.ReadKey(true).Key;
 
            if (tasta == ConsoleKey.S)
                return TipDerivare.ExtremStanga;
 
            if (tasta == ConsoleKey.D)
                return TipDerivare.ExtremDreapta;
        }
    }

    private static string Deriveaza(Gramatica gramatica, TipDerivare tipDerivare)
    {
        var sir = gramatica.Start;
        
        while (true)
        {
            if (sir.Length > LungimeMaxSir || !ContineNeterminale(sir, gramatica))
            {
                break;
            }

            switch (tipDerivare)
            {
                case TipDerivare.ExtremStanga:
                {
                    for (var i = 0; i < sir.Length; i++)
                    {
                        if (gramatica.Neterminale.Contains(sir[i].ToString()))
                        {
                            var productie = AlegeProductia(
                                sir[i].ToString(),
                                gramatica.Productii);

                            sir = sir.Remove(i, 1);
                            sir = sir.Insert(i, productie);
                            break;
                        }
                    }

                    break;
                }
                case TipDerivare.ExtremDreapta:
                {
                    for (var i = sir.Length - 1; i >= 0; i--)
                    {
                        if (gramatica.Neterminale.Contains(sir[i].ToString()))
                        {
                            var productie = AlegeProductia(
                                sir[i].ToString(),
                                gramatica.Productii);

                            sir = sir.Remove(i, 1);
                            sir = sir.Insert(i, productie);
                            break;
                        }
                    }

                    break;
                }
            }
        }
        
        return sir.Length == 0 ? "sir vid" : sir;
    }

    private static bool ContineNeterminale(string sir, Gramatica gramatica)
    {
        foreach (var neterminal in gramatica.Neterminale) 
        {
            if (sir.Contains(neterminal))
            {
                return true;
            }
        }
        return false;
    }

    private static string AlegeProductia(
        string neterminal,
        Dictionary<string, List<string>> productii)
    {
        var randomKey = Random.Shared.Next(0, productii[neterminal].Count);
        
        return productii[neterminal][randomKey] == Gramatica.SirVid
            ? "" 
            : productii[neterminal][randomKey];
    }
}
