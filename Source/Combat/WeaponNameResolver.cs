using System;
using System.Collections.Generic;
using System.Reflection;

namespace Dizzlow.ImpactCue
{
    internal static partial class CombatIntrospection
    {
        private static MethodInfo _localizedStringMethod;
        private static bool _localizedStringMethodResolved;
        private static object[] _localizedInvokeArguments;
        private static readonly Dictionary<string, string> LocalizationCache =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private const int LocalizationCacheSoftLimit = 512;
        private static readonly string[] WeaponWrapperMembers =
        {
            "Item", "Weapon", "TemplateItem", "CurrentWeapon", "RootItem"
        };
        private static readonly string[] WeaponTemplateIdMemberNames =
            { "TemplateId", "TemplateID", "templateId", "templateID", "Tpl", "_tpl" };
        private static readonly string[] TemplateObjectIdMemberNames =
            { "_id", "Id", "ID", "TemplateId", "TemplateID", "templateId" };

        private static object _cachedWeaponIdentitySource;
        private static string _cachedWeaponIdentityName;
        private static string _cachedWeaponIdentityTemplateId;

        internal static string GetWeaponDisplayName(object weapon)
        {
            if (weapon == null)
                return "WEAPON";

            var directLocalized = ReadString(weapon, "LocalizedShortName");
            if (IsUsableWeaponLabel(directLocalized))
                return directLocalized.Trim();

            var raw = ReadString(weapon, "ShortName");
            var localized = TryLocalize(raw);
            if (IsUsableWeaponLabel(localized))
                return localized.Trim();

            try
            {
                var template = ReadMember(weapon, "Template");

                var templateLocalized = ReadString(template, "LocalizedShortName");
                if (IsUsableWeaponLabel(templateLocalized))
                    return templateLocalized.Trim();

                var templateRaw = ReadString(template, "ShortName");
                localized = TryLocalize(templateRaw);
                if (IsUsableWeaponLabel(localized))
                    return localized.Trim();
            }
            catch
            {

            }

            foreach (var memberName in WeaponWrapperMembers)
            {
                try
                {
                    var inner = ReadMember(weapon, memberName);
                    if (inner == null || ReferenceEquals(inner, weapon))
                        continue;

                    var innerLocalized = ReadString(inner, "LocalizedShortName");
                    if (IsUsableWeaponLabel(innerLocalized))
                        return innerLocalized.Trim();

                    var innerRaw = ReadString(inner, "ShortName");
                    localized = TryLocalize(innerRaw);
                    if (IsUsableWeaponLabel(localized))
                        return localized.Trim();

                    var innerTemplate = ReadMember(inner, "Template");
                    var innerTemplateLocalized = ReadString(innerTemplate, "LocalizedShortName");
                    if (IsUsableWeaponLabel(innerTemplateLocalized))
                        return innerTemplateLocalized.Trim();

                    var innerTemplateRaw = ReadString(innerTemplate, "ShortName");
                    localized = TryLocalize(innerTemplateRaw);
                    if (IsUsableWeaponLabel(localized))
                        return localized.Trim();
                }
                catch
                {

                }
            }

            return GetWeaponCategoryLabel(weapon);
        }

        internal static string GetWeaponTemplateId(object weapon)
        {
            if (weapon == null)
                return string.Empty;

            var direct = ReadText(weapon, WeaponTemplateIdMemberNames);
            if (!string.IsNullOrWhiteSpace(direct))
                return direct.Trim();

            try
            {
                var template = ReadMember(weapon, "Template");
                var templateId = ReadText(template, TemplateObjectIdMemberNames);
                if (!string.IsNullOrWhiteSpace(templateId))
                    return templateId.Trim();
            }
            catch { }

            foreach (var memberName in WeaponWrapperMembers)
            {
                try
                {
                    var inner = ReadMember(weapon, memberName);
                    if (inner == null || ReferenceEquals(inner, weapon))
                        continue;

                    var innerId = ReadText(inner, WeaponTemplateIdMemberNames);
                    if (!string.IsNullOrWhiteSpace(innerId))
                        return innerId.Trim();

                    var innerTemplate = ReadMember(inner, "Template");
                    var templateId = ReadText(innerTemplate, TemplateObjectIdMemberNames);
                    if (!string.IsNullOrWhiteSpace(templateId))
                        return templateId.Trim();
                }
                catch { }
            }

            return string.Empty;
        }

        internal static void ResolveWeaponIdentity(object weapon, object aggressor, out string weaponName, out string templateId)
        {
            if (weapon != null && ReferenceEquals(weapon, _cachedWeaponIdentitySource))
            {
                weaponName = _cachedWeaponIdentityName;
                templateId = _cachedWeaponIdentityTemplateId;
            }
            else
            {
                weaponName = GetWeaponDisplayName(weapon);
                templateId = GetWeaponTemplateId(weapon);

                if (weapon != null)
                {
                    _cachedWeaponIdentitySource = weapon;
                    _cachedWeaponIdentityName = weaponName;
                    _cachedWeaponIdentityTemplateId = templateId;
                }
            }

            var needsNameFallback = IsGenericWeaponLabel(weaponName);
            var needsTemplateFallback = string.IsNullOrWhiteSpace(templateId);
            if (!needsNameFallback && !needsTemplateFallback)
                return;

            var heldItem = GetActorHeldItem(aggressor);
            if (heldItem == null || ReferenceEquals(heldItem, weapon))
                return;

            if (needsNameFallback)
            {
                var heldName = GetWeaponDisplayName(heldItem);
                if (!IsGenericWeaponLabel(heldName))
                    weaponName = heldName;
            }

            if (needsTemplateFallback)
            {
                var heldTemplateId = GetWeaponTemplateId(heldItem);
                if (!string.IsNullOrWhiteSpace(heldTemplateId))
                    templateId = heldTemplateId;
            }
        }

        internal static object GetActorHeldItem(object actor)
        {
            return TryGetActorHeldItem(actor, 0);
        }

        internal static bool IsGenericWeaponLabel(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return true;

            var text = value.Trim();
            return string.Equals(text, "WEAPON", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(text, "AR", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(text, "SMG", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(text, "SG", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(text, "SR", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(text, "PISTOL", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(text, "LMG", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(text, "MELEE", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(text, "GL", StringComparison.OrdinalIgnoreCase);
        }

        private static object TryGetActorHeldItem(object actor, int depth)
        {
            if (actor == null || depth > 5)
                return null;

            try
            {
                var handsController = ReadMember(actor, "HandsController") ??
                                      ReadMember(actor, "handsController") ??
                                      ReadMember(actor, "ObservedHandsController") ??
                                      ReadMember(actor, "FirearmController");
                var item = ReadMember(handsController, "Item") ??
                           ReadMember(handsController, "item") ??
                           ReadMember(handsController, "Weapon") ??
                           ReadMember(handsController, "CurrentWeapon");
                if (item != null)
                    return item;

                item = ReadMember(actor, "CurrentWeapon") ?? ReadMember(actor, "Weapon") ?? ReadMember(actor, "Item");
                if (item != null && !ReferenceEquals(item, actor))
                    return item;

                foreach (var memberName in ActorWrapperMembers)
                {
                    var inner = ReadMember(actor, memberName);
                    if (inner == null || ReferenceEquals(inner, actor))
                        continue;

                    item = TryGetActorHeldItem(inner, depth + 1);
                    if (item != null)
                        return item;
                }
            }
            catch
            {
            }

            return null;
        }

        internal static string LocalizeHudText(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
                return string.Empty;

            var localized = TryLocalize(key);
            return string.IsNullOrWhiteSpace(localized) ? key.Trim() : localized.Trim();
        }

        private static string TryLocalize(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
                return string.Empty;

            key = key.Trim();
            if (LocalizationCache.TryGetValue(key, out var cached))
                return cached;

            var result = string.Empty;
            try
            {
                var method = ResolveLocalizedStringMethod();
                if (method != null && _localizedInvokeArguments != null)
                {
                    _localizedInvokeArguments[0] = key;
                    var value = method.Invoke(null, _localizedInvokeArguments) as string;
                    if (IsUsableWeaponLabel(value) && !string.Equals(value.Trim(), key, StringComparison.Ordinal))
                        result = value.Trim();
                }
            }
            catch
            {

            }

            if (string.IsNullOrEmpty(result) && IsUsableWeaponLabel(key))
                result = key;

            if (LocalizationCache.Count >= LocalizationCacheSoftLimit)
                LocalizationCache.Clear();
            LocalizationCache[key] = result;
            return result;
        }

        private static MethodInfo ResolveLocalizedStringMethod()
        {
            if (_localizedStringMethodResolved)
                return _localizedStringMethod;

            _localizedStringMethodResolved = true;

            try
            {

                Assembly assemblyCSharp = null;
                var assemblies = AppDomain.CurrentDomain.GetAssemblies();
                for (var i = 0; i < assemblies.Length; i++)
                {
                    var assembly = assemblies[i];
                    if (assembly != null && string.Equals(assembly.GetName().Name, "Assembly-CSharp", StringComparison.OrdinalIgnoreCase))
                    {
                        assemblyCSharp = assembly;
                        break;
                    }
                }

                if (assemblyCSharp == null)
                    return null;

                foreach (var type in SafeGetTypes(assemblyCSharp))
                {
                    if (type == null || !type.IsAbstract || !type.IsSealed)
                        continue;

                    MethodInfo[] methods;
                    try
                    {
                        methods = type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                    }
                    catch
                    {
                        continue;
                    }

                    for (var m = 0; m < methods.Length; m++)
                    {
                        var method = methods[m];
                        if (!string.Equals(method.Name, "Localized", StringComparison.Ordinal) ||
                            method.ReturnType != typeof(string) ||
                            method.IsGenericMethodDefinition ||
                            !method.IsDefined(typeof(System.Runtime.CompilerServices.ExtensionAttribute), false))
                            continue;

                        var parameters = method.GetParameters();
                        if (parameters.Length == 0 || parameters[0].ParameterType != typeof(string))
                            continue;

                        var optionalTail = true;
                        for (var i = 1; i < parameters.Length; i++)
                        {
                            if (!parameters[i].IsOptional)
                            {
                                optionalTail = false;
                                break;
                            }
                        }

                        if (!optionalTail)
                            continue;

                        _localizedStringMethod = method;
                        _localizedInvokeArguments = new object[parameters.Length];
                        for (var i = 1; i < parameters.Length; i++)
                            _localizedInvokeArguments[i] = parameters[i].DefaultValue;
                        break;
                    }

                    if (_localizedStringMethod != null)
                        break;
                }
            }
            catch
            {
                _localizedStringMethod = null;
                _localizedInvokeArguments = null;
            }

            return _localizedStringMethod;
        }

        private static IEnumerable<Type> SafeGetTypes(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                var result = new List<Type>();
                if (ex.Types != null)
                {
                    foreach (var type in ex.Types)
                    {
                        if (type != null)
                            result.Add(type);
                    }
                }

                return result;
            }
            catch
            {
                return Array.Empty<Type>();
            }
        }

        private static bool IsUsableWeaponLabel(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return false;

            var text = value.Trim();
            if (text.Length > 48)
                return false;

            var allDigits = true;
            foreach (var c in text)
            {
                if (!char.IsDigit(c))
                {
                    allDigits = false;
                    break;
                }
            }

            if (allDigits)
                return false;

            if (text.Length == 24)
            {
                var allHex = true;
                foreach (var c in text)
                {
                    if (!Uri.IsHexDigit(c))
                    {
                        allHex = false;
                        break;
                    }
                }

                if (allHex)
                    return false;
            }

            if (text.IndexOf(" ShortName", StringComparison.OrdinalIgnoreCase) >= 0 ||
                text.IndexOf("ShortName_", StringComparison.OrdinalIgnoreCase) >= 0)
                return false;

            return true;
        }

        private static string GetWeaponCategoryLabel(object weapon)
        {
            if (weapon == null)
                return "WEAPON";

            var probes = new List<string>
            {
                weapon.GetType().Name,
                ReadText(weapon, "WeapClass", "weapClass", "WeaponClass", "weaponClass", "WeaponType", "weaponType", "Class", "Type")
            };

            try
            {
                var template = ReadMember(weapon, "Template");
                if (template != null)
                {
                    probes.Add(template.GetType().Name);
                    probes.Add(ReadText(template, "WeapClass", "weapClass", "WeaponClass", "weaponClass", "WeaponType", "weaponType", "Class", "Type", "ShortName", "Name"));

                    var props = ReadMember(template, "_props") ?? ReadMember(template, "Props");
                    if (props != null)
                        probes.Add(ReadText(props, "WeapClass", "weapClass", "WeaponClass", "weaponClass", "WeaponType", "weaponType", "Class", "Type"));
                }
            }
            catch
            {

            }

            var text = string.Join(" ", probes).ToLowerInvariant();

            if (ContainsAny(text, "sniper", "marksman", "dmr", "bolt action", "bolt-action", "sv-98", "m700", "dvl", "axmc", "t-5000"))
                return "SR";
            if (ContainsAny(text, "shotgun", "saiga-12", "mp-133", "mp-153", "mp-155", "m870", "m590", "ks-23"))
                return "SG";
            if (ContainsAny(text, "smg", "submachine", "mp5", "mp7", "mp9", "vector", "ump", "p90", "pp-19", "ppsh", "saiga-9"))
                return "SMG";
            if (ContainsAny(text, "machinegun", "machine gun", "lmg", "rpk", "pkm", "pkp"))
                return "LMG";
            if (ContainsAny(text, "pistol", "handgun", "revolver", "glock", "p226", "m9", "usp", "pl-15", "five-seven", "fn57", "rsh"))
                return "Pistol";
            if (ContainsAny(text, "melee", "knife", "machete", "sword", "axe"))
                return "Melee";
            if (ContainsAny(text, "launcher", "grenade launcher", "rpg"))
                return "GL";
            if (ContainsAny(text, "assaultrifle", "assault rifle", "assaultcarbine", "assault carbine", "carbine", "ak-", "akm", "m4a1", "hk416", "g36", "scar", "aug", "mcx", "rd-704", "mdr"))
                return "AR";

            return "WEAPON";
        }

        private static bool ContainsAny(string text, params string[] values)
        {
            if (string.IsNullOrEmpty(text))
                return false;

            foreach (var value in values)
            {
                if (text.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }

            return false;
        }
    }
}
