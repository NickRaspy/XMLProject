using System.Globalization;

namespace XMLProject.Services
{
    public interface IParser
    {
        decimal Parse(string? value);
        string Format(decimal value);
    }

    public class AmountParser : IParser
    {
        public decimal Parse(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return 0m;
            var s = value.Trim();
            decimal d;

            if (decimal.TryParse(s, NumberStyles.Number, new CultureInfo("ru-RU"), out d))
                return d;

            if (decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out d))
                return d;

            s = s.Replace(',', '.');
            return decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out d) ? d : 0m;
        }

        public string Format(decimal value) => value.ToString(CultureInfo.InvariantCulture);
    }
}