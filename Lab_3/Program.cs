using Lab_1;
using Lab_2;

namespace Lab_3;

internal class Articol
{
    public readonly ProductieLR Productie;
    public readonly int Punct;

    public Articol(ProductieLR productie, int punct)
    {
        Productie = productie;
        Punct = punct;
    }

    public string? SimbolDupaPunct()
    {
        return Punct < Productie.Dreapta.Count ? Productie.Dreapta[Punct] : null;
    }
}

public static class Program
{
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

            var ta = new Dictionary<int, Dictionary<string, string>>();
            var ts = new Dictionary<int, Dictionary<string, int>>();
            GenereazaTabele(gramatica, productii, urm, ta, ts);
            AnalizorLR.AfiseazaTabele(gramatica, ta, ts);

            Console.WriteLine("\nIntrodu sirul de validat: ");
            var linie = Console.ReadLine();
            if (linie is null)
                return 0;

            var intrare = Gramatica.SeparaSimboluri(linie, gramatica.Terminale);
            return AnalizorLR.Analizeaza(intrare, productii, ta, ts, null, null) ? 0 : 1;
        }
        catch (Exception ex)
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
            var inceput = string.Join(", ", prim[neterminal]);
            var continuare = string.Join(", ", urm[neterminal]);
            Console.WriteLine($"PRIM({neterminal}) = {{ {inceput} }}    URM({neterminal}) = {{ {continuare} }}");
        }
        Console.WriteLine();
    }

    public static Dictionary<string, HashSet<string>> CalculeazaPrim(
        Gramatica gramatica, List<ProductieLR> productii)
    {
        var prim = new Dictionary<string, HashSet<string>>();
        foreach (var neterminal in gramatica.Neterminale)
        {
            prim[neterminal] = new HashSet<string>();
        }

        foreach (var terminal in gramatica.Terminale)
        {
            prim[terminal] = new HashSet<string> { terminal };
        }

        var modificat = true;
        while (modificat)
        {
            modificat = false;
            foreach (var productie in productii)
            {
                var primDreapta = PrimSecventa(productie.Dreapta, 0, prim);
                foreach (var simbol in primDreapta)
                {
                    if (prim[productie.Stanga].Add(simbol))
                        modificat = true;
                }
            }
        }
        return prim;
    }

    private static HashSet<string> PrimSecventa(
        List<string> dreapta,
        int startIndex, 
        Dictionary<string, HashSet<string>> prim)
    {
        var rezultat = new HashSet<string>();
        for (var i = startIndex; i < dreapta.Count; i++)
        {
            var simbol = dreapta[i];
            foreach (var terminal in prim[simbol])
            {
                if (terminal != Gramatica.SirVid)
                    rezultat.Add(terminal);
            }

            if (!prim[simbol].Contains(Gramatica.SirVid))
                return rezultat;
        }

        rezultat.Add(Gramatica.SirVid);
        return rezultat;
    }

    public static Dictionary<string, HashSet<string>> CalculeazaUrm(
        Gramatica gramatica, 
        List<ProductieLR> productii,
        Dictionary<string, HashSet<string>> prim)
    {
        var urm = new Dictionary<string, HashSet<string>>();
        foreach (var neterminal in gramatica.Neterminale)
            urm[neterminal] = new HashSet<string>();

        urm[gramatica.Start].Add(Gramatica.Sfarsit);

        var modificat = true;
        while (modificat)
        {
            modificat = false;
            foreach (var productie in productii)
            {
                for (var i = 0; i < productie.Dreapta.Count; i++)
                {
                    var simbol = productie.Dreapta[i];
                    if (!urm.ContainsKey(simbol))
                        continue;

                    var primSufix = PrimSecventa(productie.Dreapta, i + 1, prim);
                    if (primSufix.Contains(Gramatica.SirVid))
                    {
                        primSufix.Remove(Gramatica.SirVid);
                        foreach (var terminal in urm[productie.Stanga])
                        {
                            if (urm[simbol].Add(terminal))
                                modificat = true;
                        }
                    }

                    foreach (var terminal in primSufix)
                    {
                        if (urm[simbol].Add(terminal))
                            modificat = true;
                    }
                }
            }
        }
        return urm;
    }

    public static void GenereazaTabele(
        Gramatica gramatica,
        List<ProductieLR> productii,
        Dictionary<string, HashSet<string>> urm,
        Dictionary<int, Dictionary<string, string>> ta,
        Dictionary<int, Dictionary<string, int>> ts)
    {
        var initiala = new ProductieLR
        {
            Numar = 0,
            Stanga = "S₀",
            Dreapta = new List<string> { gramatica.Start }
        };

        var stari = new List<List<Articol>>();
        var nucleuInitial = new List<Articol> { new(initiala, 0) };
        stari.Add(Inchidere(nucleuInitial, productii));

        var terminale = new List<string>(gramatica.Terminale);
        terminale.Sort(StringComparer.Ordinal);
        
        var toateSimbolurile = new List<string>(gramatica.Neterminale);
        toateSimbolurile.AddRange(terminale);

        for (var i = 0; i < stari.Count; i++)
        {
            ta[i] = new Dictionary<string, string>();
            ts[i] = new Dictionary<string, int>();

            foreach (var articol in stari[i])
            {
                if (articol.SimbolDupaPunct() != null)
                    continue;

                var productie = articol.Productie;
                if (productie.Numar == 0)
                {
                    AdaugaActiune(ta, i, Gramatica.Sfarsit, "acc");
                }
                else
                {
                    foreach (var terminal in urm[productie.Stanga])
                        AdaugaActiune(ta, i, terminal, $"r{productie.Numar}");
                }
            }

            foreach (var simbol in toateSimbolurile)
            {
                var stareNoua = Salt(stari[i], simbol, productii);
                if (stareNoua.Count == 0)
                    continue;

                var j = CautaStare(stari, stareNoua);
                if (j == -1)
                {
                    j = stari.Count;
                    stari.Add(stareNoua);
                }

                if (gramatica.Neterminale.Contains(simbol))
                    ts[i][simbol] = j;
                else
                    AdaugaActiune(ta, i, simbol, $"d{j}");
            }
        }
    }

    // GENINC
    private static List<Articol> Inchidere(List<Articol> articole, List<ProductieLR> productii)
    {
        var rezultat = new List<Articol>(articole);
        for (var i = 0; i < rezultat.Count; i++)
        {
            var simbol = rezultat[i].SimbolDupaPunct();
            if (simbol == null)
                continue;

            foreach (var productie in productii)
            {
                if (productie.Stanga == simbol)
                {
                    var nou = new Articol(productie, 0);
                    if (!ContineArticol(rezultat, nou))
                        rezultat.Add(nou);
                }
            }
        } 
        return rezultat;
    }

    // GENSALT
    private static List<Articol> Salt(List<Articol> stare, string simbol, List<ProductieLR> productii)
    {
        var nucleu = new List<Articol>();
        foreach (var articol in stare)
        {
            if (articol.SimbolDupaPunct() == simbol)
            {
                nucleu.Add(new Articol(articol.Productie, articol.Punct + 1));
            }
        }
        return Inchidere(nucleu, productii);
    }

    private static bool ContineArticol(List<Articol> lista, Articol articol)
    {
        return lista.Any(existent => 
            existent.Productie.Numar == articol.Productie.Numar 
            && existent.Punct == articol.Punct);
    }

    private static int CautaStare(List<List<Articol>> stari, List<Articol> stareNoua)
    {
        for (var i = 0; i < stari.Count; i++)
        {
            if (stari[i].Count != stareNoua.Count)
                continue;

            var identice = true;
            foreach (var articol in stareNoua)
            {
                if (!ContineArticol(stari[i], articol))
                {
                    identice = false;
                    break;
                }
            }

            if (identice)
                return i;
        }
        return -1;
    }

    private static void AdaugaActiune(
        Dictionary<int, Dictionary<string, string>> ta, int stare, string simbol, string actiune)
    {
        if (ta[stare].TryGetValue(simbol, out var existenta)
            && existenta != actiune)
        {
            throw new InvalidOperationException(
                $"Conflict SLR(1) în starea {stare} pe '{simbol}': {existenta} si {actiune}.");
        }

        ta[stare][simbol] = actiune;
    }
}
