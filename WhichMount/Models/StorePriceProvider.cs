using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using WhichMount.ComponentInjector;
using WhichMount.Utils;

namespace WhichMount.Models;

[InjectFields]
public partial class StorePriceProvider : IPluginComponent, IInitializable
{
    [Inject] private Configuration _configuration;

    private readonly Dictionary<uint, decimal[]> _usdPrices = new();
    private readonly Dictionary<uint, string?> _convertedLines = new();

    public Currency? Selected { get; private set; }

    public void Initialize()
    {
        Selected = Currencies.Find(_configuration.StoreCurrency);
    }

    public void Select(Currency? currency)
    {
        if (currency == Selected)
            return;

        Selected = currency;
        _convertedLines.Clear();
        _configuration.StoreCurrency = currency?.Code ?? string.Empty;
        _configuration.Save();
    }

    public string? GetConvertedPrice(MountModel mount)
    {
        if (Selected == null)
            return null;

        if (!_convertedLines.TryGetValue(mount.Id, out var line))
        {
            line = BuildLine(GetUsdPrices(mount), Selected);
            _convertedLines[mount.Id] = line;
        }

        return line;
    }

    private decimal[] GetUsdPrices(MountModel mount)
    {
        if (_usdPrices.TryGetValue(mount.Id, out var prices))
            return prices;

        prices = UsdPriceRegex().Matches(mount.AcquiredBy)
                                .Select(match => decimal.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture))
                                .ToArray();
        _usdPrices[mount.Id] = prices;
        return prices;
    }

    private static string? BuildLine(decimal[] usdPrices, Currency currency)
    {
        if (usdPrices.Length == 0)
            return null;

        var amounts = string.Join(" / ", usdPrices.Select(usd => FormatAmount(usd * currency.PerUsd)));
        return $"about {amounts} {currency.Plural}";
    }

    private static string FormatAmount(decimal amount)
    {
        return amount >= 100 
                   ? decimal.Round(amount).ToString("N0", CultureInfo.InvariantCulture) 
                   : amount.ToString("N2", CultureInfo.InvariantCulture);
    }

    [GeneratedRegex(@"Online Store - \(\$(\d+(?:\.\d+)?)")]
    private static partial Regex UsdPriceRegex();

    public void Release()
    {
        _usdPrices.Clear();
        _convertedLines.Clear();
    }
}
