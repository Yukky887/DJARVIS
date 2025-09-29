using System.Text.RegularExpressions;

namespace DJARVIS;

public class VolumeController
{
    private static readonly Dictionary<string, int> NumberWords = new()
    {
        ["ноль"] = 0,
        ["десять"] = 10,
        ["двадцать"] = 20,
        ["тридцать"] = 30,
        ["сорок"] = 40,
        ["пятьдесят"] = 50,
        ["шестьдесят"] = 60,
        ["семьдесят"] = 70,
        ["восемьдесят"] = 80,
        ["девяносто"] = 90,
        ["сто"] = 100
    };
    
    public static int ParseVolume(string text)
    {
        // если число цифрами
        var match = Regex.Match(text, @"\d+");
        if (match.Success)
            return int.Parse(match.Value);

        // если словом
        foreach (var kv in NumberWords)
        {
            if (text.Contains(kv.Key))
                return kv.Value;
        }

        return 50; // по умолчанию
    }

}