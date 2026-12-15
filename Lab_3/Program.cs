using System.Text.Json;
using Lab_1;
using Lab_2;

namespace Lab_3;

internal static class Program
{
    private readonly record struct Articol(ProductieLR Productie, int Punct, string Anticipare)
    {
        public string? SimbolDupaPunct =>
            Punct < Productie.Dreapta.Count ? Productie.Dreapta[Punct] : null;
    }

    private static int Main()
    {
        try
        {
            var gramatica = Gramatica.CitesteDinFisier();
            var productii = ProductieLR.GetProductii(gramatica);
            Console.WriteLine($"Simbol de start: {gramatica.Start}");
            ProductieLR.AfiseazaProductii(productii);

            var prim = CalculeazaPrim(gramatica, productii);
            var urm = CalculeazaUrm(gramatica, productii, prim);
            AfiseazaMultimi(gramatica, prim, urm);

            var (ta, ts) = GenereazaTabele(gramatica, productii, prim);
            AnalizorLR.AfiseazaTabele(gramatica, ta, ts);

            Console.WriteLine("\nIntrodu sirul de validat:");
            var linie = Console.ReadLine();
            if (linie is null)
                return 0;

            var intrare = Gramatica.SeparaSimboluri(linie, gramatica.Terminale);
            return AnalizorLR.Analizeaza(intrare, productii, ta, ts) ? 0 : 1;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                                       or JsonException or FormatException or InvalidOperationException)
        {
            Console.Error.WriteLine($"Eroare: {ex.Message}");
            return 1;
        }
    }

    private static void AfiseazaMultimi(
        Gramatica gramatica,
        Dictionary<string, HashSet<string>> prim,
        Dictionary<string, HashSet<string>> urm)
    {
        Console.WriteLine();

        foreach (var neterminal in gramatica.Neterminale)
        {
            var inceput = string.Join(", ", prim[neterminal].Order(StringComparer.Ordinal));
            var continuare = string.Join(", ", urm[neterminal].Order(StringComparer.Ordinal));
            Console.WriteLine($"PRIM({neterminal}) = {{ {inceput} }}    URM({neterminal}) = {{ {continuare} }}");
        }
    }

    private static Dictionary<string, HashSet<string>> CalculeazaPrim(
        Gramatica gramatica, List<ProductieLR> productii)
    {
        var prim = gramatica.Neterminale.ToDictionary(s => s, _ => new HashSet<string>());
        foreach (var terminal in gramatica.Terminale.Append(Gramatica.Sfarsit))
            prim.Add(terminal, [terminal]);

        bool modificat;
        do
        {
            modificat = false;
            foreach (var productie in productii)
            {
                var multime = prim[productie.Stanga];
                var numar = multime.Count;
                multime.UnionWith(PrimSecventa(productie.Dreapta, prim));
                modificat |= multime.Count != numar;
            }
        } while (modificat);

        return prim;
    }

    private static Dictionary<string, HashSet<string>> CalculeazaUrm(
        Gramatica gramatica, List<ProductieLR> productii, Dictionary<string, HashSet<string>> prim)
    {
        var urm = gramatica.Neterminale
            .ToDictionary(s => s, _ => new HashSet<string>());
        urm[gramatica.Start].Add(Gramatica.Sfarsit);

        bool modificat;
        do
        {
            modificat = false;
            foreach (var productie in productii)
            {
                for (var i = 0; i < productie.Dreapta.Count; i++)
                {
                    if (!urm.TryGetValue(productie.Dreapta[i], out var multime))
                        continue;

                    var primSufix = PrimSecventa(productie.Dreapta.Skip(i + 1), prim);
                    var numar = multime.Count;
                    if (primSufix.Remove(Gramatica.SirVid))
                        multime.UnionWith(urm[productie.Stanga]);
                    multime.UnionWith(primSufix);
                    modificat |= multime.Count != numar;
                }
            }
        } while (modificat);

        return urm;
    }

    private static HashSet<string> PrimSecventa(
        IEnumerable<string> secventa, 
        Dictionary<string, HashSet<string>> prim)
    {
        HashSet<string> rezultat = [];
        foreach (var simbol in secventa)
        {
            rezultat.UnionWith(prim[simbol]);
            if (!rezultat.Remove(Gramatica.SirVid))
                return rezultat;
        }
        rezultat.Add(Gramatica.SirVid);
        return rezultat;
    }

    private static 
        (Dictionary<int, Dictionary<string, string>> TA, 
        Dictionary<int, Dictionary<string, int>> TS) 
        GenereazaTabele(
        Gramatica gramatica,
        List<ProductieLR> productii,
        Dictionary<string, HashSet<string>> prim)
    {
        var productiiDupaStanga = productii.ToLookup(p => p.Stanga);
        var initiala = new ProductieLR
        {
            Numar = 0, 
            Stanga = "S₀", 
            Dreapta = [gramatica.Start]
        };
        
        List<HashSet<Articol>> stari = [Inchidere( [
            new Articol(
            initiala,
            0,
            Gramatica.Sfarsit)
        ])];
        
        var ta = new Dictionary<int, Dictionary<string, string>>();
        var ts = new Dictionary<int, Dictionary<string, int>>();

        for (var i = 0; i < stari.Count; i++)
        {
            ta[i] = new Dictionary<string, string>();
            ts[i] = new Dictionary<string, int>();
            
            foreach (var grup in stari[i]
                         .GroupBy(a => a.SimbolDupaPunct)
                         .OrderBy(g => g.Key, StringComparer.Ordinal))
            {
                if (grup.Key is not { } simbol)
                {
                    foreach (var articol in grup)
                    {
                        var numar = articol.Productie.Numar;
                        AdaugaActiune(
                            i,
                            articol.Anticipare,
                            numar == 0 ? "acc" : $"r{numar}");
                    }
                    continue;
                }

                var salt = Inchidere(grup.Select(a => a with { Punct = a.Punct + 1 }));
                var j = stari.FindIndex(stare => stare.SetEquals(salt));
                
                if (j == -1)
                {
                    j = stari.Count;
                    stari.Add(salt);
                }

                if (gramatica.Neterminale.Contains(simbol))
                {
                    ts[i][simbol] = j;
                }
                else
                {
                    AdaugaActiune(i, simbol, $"d{j}");
                }
            }
        }
        return (ta, ts);

        HashSet<Articol> Inchidere(IEnumerable<Articol> nucleu)
        {
            var articole = nucleu.ToHashSet();
            var dePrelucrat = new Queue<Articol>(articole);
            while (dePrelucrat.TryDequeue(out var articol))
            {
                if (articol.SimbolDupaPunct is not { } simbol || 
                    !productiiDupaStanga.Contains(simbol))
                    continue;

                var sufix = articol.Productie.Dreapta.Skip(articol.Punct + 1);
                var anticipari = PrimSecventa(sufix.Append(articol.Anticipare), prim);
                
                foreach (var productie in productiiDupaStanga[simbol])
                {
                    foreach (var anticipare in anticipari)
                    {
                        var nou = new Articol(productie, 0, anticipare);
                        if (articole.Add(nou))
                            dePrelucrat.Enqueue(nou);
                    }
                }
            }
            return articole;
        }

        void AdaugaActiune(int stare, string simbol, string actiune)
        {
            if (ta[stare].TryGetValue(simbol, out var existenta) && existenta != actiune)
                throw new InvalidOperationException(
                    $"Conflict LR(1) în starea {stare} pe '{simbol}': {existenta} si {actiune}.");

            ta[stare][simbol] = actiune;
        }
    }
}
