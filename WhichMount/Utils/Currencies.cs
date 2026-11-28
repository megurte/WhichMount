using System;
using System.Linq;

namespace WhichMount.Utils;

public sealed record Currency(string Code, string Name, string Plural, decimal PerUsd)
{
    public string Label => $"{Code} - {Name}";
}

public static class Currencies
{
    public const string RatesDate = "2026-11-28";

    public static readonly Currency[] All =
    [
        new("BRL", "Brazilian real", "reais", 5.584m),
        new("UAH", "Ukrainian hryvnia", "hryvnias", 45.06m),
        new("RUB", "Russian ruble", "rubles", 82.13m),
        new("KZT", "Kazakhstani tenge", "tenge", 458.0m),
        new("PLN", "Polish zloty", "zloty", 4.081m),
        new("CZK", "Czech koruna", "korunas", 22.30m),
        new("TRY", "Turkish lira", "lira", 50.77m),
        new("CNY", "Chinese yuan", "yuan", 6.671m),
        new("KRW", "South Korean won", "won", 1335.1m),
        new("TWD", "New Taiwan dollar", "New Taiwan dollars", 32.98m),
        new("HKD", "Hong Kong dollar", "Hong Kong dollars", 7.829m),
        new("SGD", "Singapore dollar", "Singapore dollars", 1.290m),
        new("THB", "Thai baht", "baht", 33.95m),
        new("PHP", "Philippine peso", "Philippine pesos", 63.78m),
        new("IDR", "Indonesian rupiah", "rupiah", 18322m),
        new("INR", "Indian rupee", "rupees", 92.98m),
        new("MXN", "Mexican peso", "Mexican pesos", 19.63m),
        new("ARS", "Argentine peso", "Argentine pesos", 1600.9m),
        new("CLP", "Chilean peso", "Chilean pesos", 1040.3m),
        new("COP", "Colombian peso", "Colombian pesos", 3574.9m),
        new("CAD", "Canadian dollar", "Canadian dollars", 1.424m),
        new("AUD", "Australian dollar", "Australian dollars", 1.504m),
        new("CHF", "Swiss franc", "Swiss francs", 0.836m),
        new("SEK", "Swedish krona", "kronor", 10.25m),
        new("NOK", "Norwegian krone", "kroner", 9.786m),
    ];

    public static Currency? Find(string? code)
        => string.IsNullOrEmpty(code)
               ? null
               : All.FirstOrDefault(currency => string.Equals(currency.Code, code, StringComparison.OrdinalIgnoreCase));
}
