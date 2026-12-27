using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace Dizzlow.ImpactCue;

[Flags]
internal enum SupplyKind : uint
{
    Loose = 1, Magazine = 2, Fits = 4, Mounted = 8,
    Grenade = 16, Compass = 32, SameCaliber = 64
}

[StructLayout(LayoutKind.Sequential)]
internal readonly struct Supply(SupplyKind kind, int count)
{
    public readonly SupplyKind Kind = kind;
    public readonly int Count = count;
}

[StructLayout(LayoutKind.Sequential)]
internal struct Totals
{
    public int Loose, Reserve, Grenades, Magazines, Compass;
}

internal static unsafe class ImpactCore
{
    private const string Module = "ImpactCue.Core";
    private static readonly IntPtr Handle;

    static ImpactCore()
    {
        var assembly = typeof(ImpactCore).Assembly;
        var file = Path.Combine(Path.GetDirectoryName(assembly.Location)!, "Native", Module + ".dll");
        Handle = NativeLibrary.Load(file);
        NativeLibrary.SetDllImportResolver(assembly, (name, _, _) => name == Module ? Handle : IntPtr.Zero);
    }

    [DllImport(Module, EntryPoint = "impact_supplies", CallingConvention = CallingConvention.Cdecl)]
    private static extern Totals Count(Supply* items, int count);

    [DllImport(Module, EntryPoint = "impact_hand", CallingConvention = CallingConvention.Cdecl)]
    internal static extern float HandRatio(float current, float maximum, float normal);

    [DllImport(Module, EntryPoint = "impact_bearing", CallingConvention = CallingConvention.Cdecl)]
    internal static extern float Bearing(float right, float forward);

    [DllImport(Module, EntryPoint = "impact_latin", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Latin(char* source, int length, char* dest, int capacity);

    internal static Totals Summarize(List<Supply> items)
    {
        var supplies = CollectionsMarshal.AsSpan(items);
        fixed (Supply* buffer = supplies)
            return Count(buffer, supplies.Length);
    }

    internal static string LatinName(string name)
    {
        if (string.IsNullOrEmpty(name) || name.Length > 256)
            return name;
        Span<char> output = stackalloc char[name.Length * 4];
        fixed (char* input = name)
        fixed (char* dest = output)
        {
            int length = Latin(input, name.Length, dest, output.Length);
            return length > 0 && length <= output.Length ? new string(output[..length]) : name;
        }
    }
}
