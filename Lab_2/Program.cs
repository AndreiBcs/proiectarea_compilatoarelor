// ReSharper disable InconsistentNaming
using Lab_1;

namespace Lab_2;

public class ProductieLR
{
    public int Numar { get; init; }
    public string Stanga { get; init; } = "";
    public List<string> Dreapta { get; init; } = new();

    public static List<ProductieLR> GetProductii()
    {
        return GetProductii(new Gramatica
        {
            Start = "E",
            Neterminale = ["E", "T", "F"],
            Terminale = ["id", "+", "*", "(", ")"],
            Productii = new Dictionary<string, List<string>>
            {
                ["E"] = ["E+T", "T"],
                ["T"] = ["T*F", "F"],
                ["F"] = ["(E)", "id"]
            }
        });
    }

    public static List<ProductieLR> GetProductii(Gramatica gramatica)
    {
        var simboluri = gramatica.Neterminale.Concat(gramatica.Terminale);
        List<ProductieLR> productii = [];
        foreach (var (stanga, alternative) in gramatica.Productii)
        {
            foreach (var dreapta in alternative)
            {
                productii.Add(new ProductieLR
                {
                    Numar = productii.Count + 1,
                    Stanga = stanga,
                    Dreapta = dreapta.Trim() == Gramatica.SirVid ? [] : Gramatica.SeparaSimboluri(dreapta, simboluri)
                });
            }
        }
        return productii;
    }

    public override string ToString()
    {
        var dreapta = Dreapta.Count == 0 ? Gramatica.SirVid : string.Join(" ", Dreapta);
        return $"{Stanga} -> {dreapta}";
    }

    public static void AfiseazaProductii(IEnumerable<ProductieLR> productii)
    {
        foreach (var productie in productii)
            Console.WriteLine($"{productie.Numar}. {productie}");
    }
}

internal class ElementStiva
{
    public string Simbol { get; set; } = "";
    public int Stare { get; init; }
}

internal class Program
{
    private static readonly Dictionary<int, Dictionary<string, string>> TA = new()
    {
        { 0, new Dictionary<string, string>
            {
                { "id", "d5" },
                { "(", "d4" }
            }
        },
        { 1, new Dictionary<string, string>
            {
                { "+", "d6" },
                { Gramatica.Sfarsit, "acc" }
            }
        },
        { 2, new Dictionary<string, string>
            {
                { "+", "r2" },
                { "*", "d7" },
                { ")", "r2" },
                { Gramatica.Sfarsit, "r2" }
            }
        },
        { 3, new Dictionary<string, string>
            {
                { "+", "r4" },
                { "*", "r4" },
                { ")", "r4" },
                { Gramatica.Sfarsit, "r4" }
            }
        },
        { 4, new Dictionary<string, string>
            {
                { "id", "d5" },
                { "(", "d4" }
            }
        },
        { 5, new Dictionary<string, string>
            {
                { "+", "r6" },
                { "*", "r6" },
                { ")", "r6" },
                { Gramatica.Sfarsit, "r6" }
            }
        },
        { 6, new Dictionary<string, string>
            {
                { "id", "d5" },
                { "(", "d4" }
            }
        },
        { 7, new Dictionary<string, string>
            {
                { "id", "d5" },
                { "(", "d4" }
            }
        },
        { 8, new Dictionary<string, string>
            {
                { "+", "d6" },
                { ")", "d11" }
            }
        },
        { 9, new Dictionary<string, string>
            {
                { "+", "r1" },
                { "*", "d7" },
                { ")", "r1" },
                { Gramatica.Sfarsit, "r1" }
            }
        },
        { 10, new Dictionary<string, string>
            {
                { "+", "r3" },
                { "*", "r3" },
                { ")", "r3" },
                { Gramatica.Sfarsit, "r3" }
            }
        },
        { 11, new Dictionary<string, string>
            {
                { "+", "r5" },
                { "*", "r5" },
                { ")", "r5" },
                { Gramatica.Sfarsit, "r5" }
            }
        }
    };
    private static readonly  Dictionary<int, Dictionary<string, int>> TS = new()
    {
        { 0, new Dictionary<string, int>
            {
                { "E", 1 },
                { "T", 2 },
                { "F", 3 }
            }
        },
        { 1, new Dictionary<string, int>() },
        { 2, new Dictionary<string, int>() },
        { 3, new Dictionary<string, int>() },
        { 4, new Dictionary<string, int>
            {
                { "E", 8 },
                { "T", 2 },
                { "F", 3 }
            }
        },
        { 5, new Dictionary<string, int>() },
        { 6, new Dictionary<string, int>
            {
                { "T", 9 },
                { "F", 3 }
            }
        },
        { 7, new Dictionary<string, int>
            {
                { "F", 10 }
            }
        },
        { 8, new Dictionary<string, int>() },
        { 9, new Dictionary<string, int>() },
        { 10, new Dictionary<string, int>() },
        { 11, new Dictionary<string, int>() }
    };
    
    private static void Main()
    {
        Console.WriteLine("introdu sirul de validat:");
        var inputLine = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(inputLine))
        {
            Console.WriteLine("sir invalid");
            return;
        }

        var intrare = inputLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        AnalizorLR.Analizeaza(intrare, ProductieLR.GetProductii(), TA, TS, null, null);
    }
}

public static class AnalizorLR
{
    public static void AfiseazaTabele(
        Gramatica gramatica,
        Dictionary<int, Dictionary<string, string>> ta,
        Dictionary<int, Dictionary<string, int>> ts)
    {
        var terminale = gramatica.Terminale.Append(Gramatica.Sfarsit).ToArray();
        var neterminale = gramatica.Neterminale;
        var latime = Math.Max(6, terminale.Concat(neterminale).Max(s => s.Length) + 1);
        
        Console.WriteLine($"Stare | {"TA".PadRight(terminale.Length * latime)} | TS");
        Console.WriteLine($"      |{Celule(terminale)} |{Celule(neterminale)}");

        for (var i = 0; i < ta.Count; i++)
        {
            var i1 = i;
            var actiuni = terminale.Select(s => ta[i1].GetValueOrDefault(s) ?? "");
            var i2 = i;
            var salturi = neterminale.Select(s => ts[i2].TryGetValue(s, out var salt) ? salt.ToString() : "");
            Console.WriteLine($"{i,5} |{Celule(actiuni)} |{Celule(salturi)}");
        }

        return;

        string Celule(IEnumerable<string> valori) => string.Concat(valori.Select(v => v.PadLeft(latime)));
    }

    public static bool Analizeaza(IReadOnlyList<string> intrare,
        IReadOnlyList<ProductieLR> productii,
        Dictionary<int, Dictionary<string, string>> TA,
        Dictionary<int, Dictionary<string, int>> TS,
        Action<int>? laDeplasare = null,
        Action<ProductieLR>? laReducere = null)
    {
        if (intrare.Contains(Gramatica.Sfarsit))
        {
            Console.WriteLine("Eroare: $ este rezervat pentru sfarsitul sirului.");
            return false;
        }

        Stack<ElementStiva> stiva = new();
        stiva.Push(new ElementStiva { Simbol = Gramatica.Sfarsit, Stare = 0 });

        var pozitieIntrare = 0;

        while (true)
        {
            var stareCurenta = stiva.Peek().Stare;
            var simbolCurent = pozitieIntrare == intrare.Count ? Gramatica.Sfarsit : intrare[pozitieIntrare];

            if (!TA.TryGetValue(stareCurenta, out var linie)
                || !linie.TryGetValue(simbolCurent, out var actiune))
            {
                Console.WriteLine($"Eroare: sintaxa invalida la '{simbolCurent}' (starea {stareCurenta}).");
                return false;
            }

            if (actiune == "acc")
            {
                Console.WriteLine("Sirul este acceptat.");
                return true;
            }

            if (actiune.StartsWith('d'))
            {
                var stareNoua = int.Parse(actiune[1..]);
                
                stiva.Push(new ElementStiva
                {
                    Simbol = simbolCurent,
                    Stare = stareNoua
                });
                
                laDeplasare?.Invoke(pozitieIntrare);
                pozitieIntrare++;
                Console.WriteLine($"Deplasare ({actiune}): s-a pus '{simbolCurent}' cu starea {stareNoua} pe stiva.");
            }
            else if (actiune.StartsWith('r'))
            {
                var numarProductie = int.Parse(actiune[1..]);
                var productie = productii.First(p => p.Numar == numarProductie);
                laReducere?.Invoke(productie);

                var elementeDeSters = productie.Dreapta.Count;

                for (var i = 0; i < elementeDeSters; i++)
                {
                    stiva.Pop();
                }
                
                var stareAnterioara = stiva.Peek().Stare;

                if (!TS.TryGetValue(stareAnterioara, out var value1) ||
                    !value1.TryGetValue(productie.Stanga, out var stareSalt))
                {
                    Console.WriteLine($"Eroare în TS pentru starea {stareAnterioara} si neterminalul {productie.Stanga}.");
                    return false;
                }

                stiva.Push(new ElementStiva
                {
                    Simbol = productie.Stanga,
                    Stare = stareSalt
                });

                Console.WriteLine($"Reducere ({actiune}): s-a aplicat {productie}, salt la starea {stareSalt}.");
            }
        }
    }
}
