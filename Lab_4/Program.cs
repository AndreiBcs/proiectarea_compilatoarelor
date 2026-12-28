using System.Text.RegularExpressions;
using Lab_1;
using Lab_2;

namespace Lab_4;

internal static class Program
{
    private static int Main()
    {
        var gramatica = Gramatica.CitesteDinFisier(
            Path.Combine(AppContext.BaseDirectory, "Data", "expresii.in.json"));
        var productii = ProductieLR.GetProductii(gramatica);
        var prim = Lab_3.Program.CalculeazaPrim(gramatica, productii);
        var urm = Lab_3.Program.CalculeazaUrm(gramatica, productii, prim);
        var ta = new Dictionary<int, Dictionary<string, string>>();
        var ts = new Dictionary<int, Dictionary<string, int>>();

        ProductieLR.AfiseazaProductii(productii);
        Lab_3.Program.GenereazaTabele(gramatica, productii, urm, ta, ts);
        AnalizorLR.AfiseazaTabele(gramatica, ta, ts);

        Console.WriteLine("Introdu expresia aritmetica:");
        var expresie = Console.ReadLine();
        if (expresie is null)
            return 0;

        var lexeme = Regex.Matches(expresie, @"\w+|\S")
            .Select(match => match.Value)
            .ToList();
        var intrare = lexeme
            .Select(token => Regex.IsMatch(token, @"^\w+$") ? "a" : token)
            .ToList();
        Stack<string> atribute = new();
        List<string> cod = [];

        var acceptat = AnalizorLR.Analizeaza(
            intrare,
            productii,
            ta,
            ts,
            pozitie =>
            {
                if (intrare[pozitie] == "a")
                    atribute.Push(lexeme[pozitie]);
            },
            productie => GenereazaCod(productie, atribute, cod));

        if (!acceptat)
            return 1;

        Console.WriteLine("Cod intermediar:");
        foreach (var instructiune in cod)
            Console.WriteLine(instructiune);

        Console.WriteLine($"Rezultat: {atribute.Peek()}");
        return 0;
    }

    private static void GenereazaCod(
        ProductieLR productie,
        Stack<string> atribute,
        ICollection<string> cod)
    {
        var dreapta = productie.Dreapta;
        if (dreapta.Count == 3 && dreapta[1] is "+" or "-" or "*" or "/")
        {
            var operandDreapta = atribute.Pop();
            var operandStanga = atribute.Pop();
            var temporar = $"t{cod.Count + 1}";
            cod.Add($"{temporar}={operandStanga}{dreapta[1]}{operandDreapta}");
            atribute.Push(temporar);
        }
        else if (dreapta.Count == 4 && dreapta[0] == "-" && dreapta[1] == "(")
        {
            var operand = atribute.Pop();
            var temporar = $"t{cod.Count + 1}";
            cod.Add($"{temporar}=uminus {operand}");
            atribute.Push(temporar);
        }
    }
}