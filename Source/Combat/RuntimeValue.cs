using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using EFT;
using Il2CppInterop.Runtime.InteropTypes;

namespace Dizzlow.ImpactCue;

internal static class RuntimeValue
{
    internal static bool IsMissing(object value) =>
        value is null or Il2CppObjectBase { WasCollected: true };

    internal static string Text(object value)
    {
        if (value is string text)
            return text;
        if (value is MongoID id)
            return id.WasCollected ? string.Empty : id._stringID ?? string.Empty;
        if (value is null or Il2CppObjectBase)
            return string.Empty;
        if (value.GetType().FullName == "Newtonsoft.Json.Linq.JValue")
            value = value.GetType().GetProperty("Value")?.GetValue(value);

        return value switch
        {
            string s => s,
            Enum e => e.ToString(),
            bool b => b.ToString(),
            char c => c.ToString(),
            Guid guid => guid.ToString(),
            byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal =>
                ((IFormattable)value).ToString(null, CultureInfo.InvariantCulture),
            _ => string.Empty
        };
    }

    internal static int Fingerprint(object value) => value switch
    {
        null => 0,
        string text => StringComparer.Ordinal.GetHashCode(text),
        MongoID id => id.WasCollected ? 0 : HashCode.Combine(id._timeStamp, id._counter),
        Enum e => e.GetHashCode(),
        bool b => b ? 1 : 0,
        char c => c,
        byte n => n,
        sbyte n => n,
        short n => n,
        ushort n => n,
        int n => n,
        uint n => n.GetHashCode(),
        long n => n.GetHashCode(),
        ulong n => n.GetHashCode(),
        Guid guid => guid.GetHashCode(),
        _ => RuntimeHelpers.GetHashCode(value)
    };
}