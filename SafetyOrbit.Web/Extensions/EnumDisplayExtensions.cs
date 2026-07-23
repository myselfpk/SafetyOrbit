using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text.RegularExpressions;

namespace SafetyOrbit.Web.Extensions;

public static class EnumDisplayExtensions
{
    public static string ToDisplayName(this Enum value)
    {
        var member = value.GetType().GetMember(value.ToString()).FirstOrDefault();
        var displayAttribute = member?.GetCustomAttribute<DisplayAttribute>();

        if (!string.IsNullOrWhiteSpace(displayAttribute?.Name))
        {
            return displayAttribute.Name;
        }

        var label = Regex.Replace(value.ToString(), "([a-z0-9])([A-Z])", "$1 $2");
        label = Regex.Replace(label, "([A-Z]+)([A-Z][a-z])", "$1 $2");

        return label
            .Replace("Pv ", "PV ", StringComparison.Ordinal)
            .Replace("Icsr", "ICSR", StringComparison.Ordinal);
    }
}
