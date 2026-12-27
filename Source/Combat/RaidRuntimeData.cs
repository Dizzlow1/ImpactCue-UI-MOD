using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using Comfort.Common;
using EFT;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal sealed class RuntimeTransitRecord
    {
        internal object Source;
        internal object Point;
        internal object Settings;
        internal string SourceMember = string.Empty;
        internal string Identifier = string.Empty;
        internal string Destination = string.Empty;
        internal string Description = string.Empty;
        internal Vector3 Position;
    }

    internal static class RaidRuntimeData
    {
        private const BindingFlags AnyInstance =
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static readonly List<RuntimeTransitRecord> TransitRecordsInternal =
            new List<RuntimeTransitRecord>(32);
        private static readonly HashSet<object> SeenTransitObjects =
            new HashSet<object>(ReferenceComparer.Instance);

        private static object _exfiltrationController;
        private static ulong _capturedSceneHandle = ulong.MaxValue;
        private static bool _shapeDumpedThisRaid;
        private static MethodBase _capturedFromMethod;

        internal static object ExfiltrationController => _exfiltrationController;
        internal static IReadOnlyList<RuntimeTransitRecord> TransitRecords => TransitRecordsInternal;
        internal static MethodBase CapturedFromMethod => _capturedFromMethod;

        internal static void Reset()
        {
            _exfiltrationController = null;
            _capturedSceneHandle = ulong.MaxValue;
            _shapeDumpedThisRaid = false;
            _capturedFromMethod = null;
            TransitRecordsInternal.Clear();
            SeenTransitObjects.Clear();
        }

        internal static void ResetForNewRaid(ulong sceneHandle)
        {
            if (_capturedSceneHandle == sceneHandle)
                return;

            _exfiltrationController = null;
            _capturedSceneHandle = sceneHandle;
            _shapeDumpedThisRaid = false;
            _capturedFromMethod = null;
            TransitRecordsInternal.Clear();
            SeenTransitObjects.Clear();
        }

        internal static bool TryCaptureFromWorld(GameWorld world, MethodBase sourceMethod = null, object sourceInstance = null)
        {
            if (world == null)
                return false;

            object controller = null;

            if (sourceInstance != null && LooksLikeExfiltrationController(sourceInstance))
                controller = sourceInstance;

            if (controller == null)
                controller = ReadMember(world, "ExfiltrationController");

            if (controller == null && sourceInstance != null)
                controller = FindControllerOnObject(sourceInstance);

            if (controller == null)
                controller = FindControllerOnObject(world);

            if (controller == null)
                return false;

            CaptureController(controller, sourceMethod);
            return true;
        }

        internal static bool WriteAuditNow()
        {
            try
            {
                if (_exfiltrationController == null)
                {
                    var world = Singleton<GameWorld>.Instance;
                    if (world != null)
                        TryCaptureFromWorld(world);
                }

                if (_exfiltrationController == null)
                {
                    Plugin.Log?.LogWarning("ImpactCue runtime audit: no ExfiltrationController is available yet.");
                    return false;
                }

                DumpControllerShape(_exfiltrationController, _capturedFromMethod);
                return true;
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("ImpactCue runtime audit failed: " + ex.Message);
                return false;
            }
        }

        internal static void CaptureAfterExfilInitialization(object sourceInstance, MethodBase originalMethod)
        {
            try
            {
                var world = Singleton<GameWorld>.Instance;
                if (world != null && TryCaptureFromWorld(world, originalMethod, sourceInstance))
                    return;

                if (sourceInstance != null && LooksLikeExfiltrationController(sourceInstance))
                    CaptureController(sourceInstance, originalMethod);
            }
            catch (Exception ex)
            {
                if (Plugin.IsDebugLoggingEnabled)
                    Plugin.Debug("Raid runtime capture failed: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private static void CaptureController(object controller, MethodBase sourceMethod)
        {
            if (controller == null)
                return;

            var changed = !ReferenceEquals(_exfiltrationController, controller);
            var firstRealInitHook = sourceMethod != null && _capturedFromMethod == null;

            _exfiltrationController = controller;
            if (sourceMethod != null)
                _capturedFromMethod = sourceMethod;

            if (changed || sourceMethod != null || TransitRecordsInternal.Count == 0)
                RebuildTransitCache(controller);

            if (firstRealInitHook)
                _shapeDumpedThisRaid = false;

            if (!_shapeDumpedThisRaid)
            {
                _shapeDumpedThisRaid = true;
                var source = sourceMethod != null
                    ? sourceMethod.DeclaringType?.FullName + "." + sourceMethod.Name
                    : "GameWorld fallback";

                Plugin.Log?.LogInfo(
                    "ImpactCue runtime data: controller=" + controller.GetType().FullName +
                    ", transitRecords=" + TransitRecordsInternal.Count +
                    ", source=" + source);

                if (Plugin.IsDebugLoggingEnabled)
                    DumpControllerShape(controller, sourceMethod);
            }
        }

        private static void RebuildTransitCache(object controller)
        {
            TransitRecordsInternal.Clear();
            SeenTransitObjects.Clear();

            if (controller == null)
                return;

            var namedMembers = new[]
            {
                "pointsById", "PointsById",
                "TransitPoints", "CurrentTransitPoints", "ActiveTransitPoints",
                "AvailableTransitPoints", "EligibleTransitPoints", "Transitions",
                "LocationTransitions", "Transits",
                "ExfiltrationPoints", "ScavExfiltrationPoints"
            };

            for (var i = 0; i < namedMembers.Length; i++)
            {
                var value = ReadMember(controller, namedMembers[i]);
                CaptureCollection(value, namedMembers[i]);
            }

            try
            {
                var type = controller.GetType();

                var fields = type.GetFields(AnyInstance);
                for (var i = 0; i < fields.Length; i++)
                {
                    var field = fields[i];
                    if (field == null || field.FieldType == typeof(string) ||
                        !typeof(IEnumerable).IsAssignableFrom(field.FieldType))
                        continue;

                    object value;
                    try { value = field.GetValue(controller); }
                    catch { continue; }

                    CaptureCollection(value, field.Name);
                }
            }
            catch (Exception ex)
            {
                if (Plugin.IsDebugLoggingEnabled)
                    Plugin.Debug("Transit cache collection audit failed: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private static void CaptureCollection(object value, string memberName)
        {
            if (value == null || value is string || !(value is IEnumerable enumerable))
                return;

            var count = 0;
            foreach (var raw in enumerable)
            {
                if (count++ >= 256)
                    break;

                var item = UnwrapKeyValuePair(raw);
                if (item == null)
                    continue;

                CaptureTransitCandidate(item, memberName);
            }
        }

        private static void CaptureTransitCandidate(object source, string memberName)
        {
            if (source == null)
                return;

            object point =
                ReadMember(source, "TransitPoint") ??
                ReadMember(source, "LocationTransition") ??
                ReadMember(source, "ExfiltrationPoint") ??
                ReadMember(source, "Point") ??
                source;

            object settings =
                ReadMember(point, "parameters") ??
                ReadMember(point, "Parameters") ??
                ReadMember(source, "parameters") ??
                ReadMember(source, "Parameters") ??
                ReadMember(point, "Settings") ??
                ReadMember(source, "Settings") ??
                ReadMember(point, "Data") ??
                ReadMember(source, "Data");

            if (!TryGetPosition(point, out var position) && !TryGetPosition(source, out position))
                return;

            var destination =
                ReadDestination(settings) ??
                ReadDestination(point) ??
                ReadDestination(source) ??
                FindNestedDestination(settings, 0) ??
                FindNestedDestination(point, 0) ??
                FindNestedDestination(source, 0) ??
                string.Empty;

            var description =
                ReadString(settings, "description", "Description", "displayName", "DisplayName", "LocalizedName") ??
                ReadString(point, "description", "Description", "displayName", "DisplayName", "LocalizedName") ??
                ReadString(source, "description", "Description", "displayName", "DisplayName", "LocalizedName") ??
                string.Empty;

            var identifier =
                ReadString(settings, "Identifier", "identifier", "Id", "ID", "Name", "PointName", "TransitName") ??
                ReadString(point, "Identifier", "identifier", "Id", "ID", "Name", "PointName", "TransitName") ??
                ReadString(source, "Identifier", "identifier", "Id", "ID", "Name", "PointName", "TransitName") ??
                string.Empty;

            var semantic =
                ContainsTransitWord(memberName) ||
                ContainsTransitWord(source.GetType().Name) ||
                ContainsTransitWord(point.GetType().Name) ||
                !string.IsNullOrWhiteSpace(destination) ||
                ReadMember(source, "TransitPoint") != null ||
                ReadMember(source, "LocationTransition") != null;

            if (!semantic)
                return;

            var identity = point ?? source;
            if (!SeenTransitObjects.Add(identity))
                return;

            TransitRecordsInternal.Add(new RuntimeTransitRecord
            {
                Source = source,
                Point = point,
                Settings = settings,
                SourceMember = memberName ?? string.Empty,
                Identifier = identifier.Trim(),
                Destination = destination.Trim(),
                Description = description.Trim(),
                Position = position
            });
        }

        private static object FindControllerOnObject(object owner)
        {
            if (owner == null)
                return null;

            try
            {
                var type = owner.GetType();
                var fields = type.GetFields(AnyInstance);
                for (var i = 0; i < fields.Length && i < 96; i++)
                {
                    object value;
                    try { value = fields[i].GetValue(owner); }
                    catch { continue; }

                    if (LooksLikeExfiltrationController(value))
                        return value;
                }
            }
            catch { }

            return null;
        }

        internal static bool LooksLikeExfiltrationController(object value)
        {
            if (value == null)
                return false;

            var type = value.GetType();
            var name = type.Name ?? string.Empty;
            if (name.IndexOf("ExfiltrationController", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;

            var score = 0;
            if (HasMember(type, "ExfiltrationPoints")) score += 3;
            if (HasMember(type, "ScavExfiltrationPoints")) score += 2;
            if (HasMember(type, "EligiblePoints")) score += 3;
            if (HasMember(type, "GetEligiblePoints")) score += 3;
            if (HasMember(type, "TransitPoints")) score += 2;
            if (HasMember(type, "Transitions")) score += 2;

            return score >= 5;
        }

        private static bool HasMember(Type type, string name)
        {
            if (type == null)
                return false;

            return type.GetField(name, AnyInstance) != null ||
                   type.GetProperty(name, AnyInstance) != null ||
                   type.GetMethod(name, AnyInstance) != null;
        }

        private static object ReadMember(object instance, string name)
        {
            if (RuntimeValue.IsMissing(instance) || string.IsNullOrEmpty(name))
                return null;

            try
            {
                var type = instance.GetType();
                var property = type.GetProperty(name, AnyInstance);
                if (property != null && property.GetIndexParameters().Length == 0)
                    return property.GetValue(instance, null);

                var field = type.GetField(name, AnyInstance);
                if (field != null)
                    return field.GetValue(instance);
            }
            catch { }

            return null;
        }

        private static string ReadString(object instance, params string[] names)
        {
            if (instance == null || names == null)
                return null;

            for (var i = 0; i < names.Length; i++)
            {
                var value = ReadMember(instance, names[i]);
                if (value == null)
                    continue;

                var text = RuntimeValue.Text(value);
                if (!string.IsNullOrWhiteSpace(text))
                    return text;
            }

            return null;
        }

        private static string FindNestedDestination(object instance, int depth)
        {
            if (depth > 2 || instance is string || RuntimeValue.IsMissing(instance))
                return null;

            try
            {
                var type = instance.GetType();
                if (type.IsPrimitive || type.IsEnum || type == typeof(decimal))
                    return null;

                var fields = type.GetFields(AnyInstance);
                for (var i = 0; i < fields.Length && i < 64; i++)
                {
                    var field = fields[i];
                    if (field == null || (!IsDestinationMemberName(field.Name) &&
                        !(depth < 2 && ShouldInspectNestedTransitMember(field.Name))))
                        continue;

                    object value;
                    try { value = field.GetValue(instance); }
                    catch { continue; }

                    if (value == null)
                        continue;

                    if (IsDestinationMemberName(field.Name))
                    {
                        var text = RuntimeValue.Text(value);
                        if (!string.IsNullOrWhiteSpace(text))
                            return text;
                    }

                    if (depth < 2 && ShouldInspectNestedTransitMember(field.Name))
                    {
                        var nested = FindNestedDestination(value, depth + 1);
                        if (!string.IsNullOrWhiteSpace(nested))
                            return nested;
                    }
                }

                var properties = type.GetProperties(AnyInstance);
                for (var i = 0; i < properties.Length && i < 64; i++)
                {
                    var property = properties[i];
                    if (property == null || property.GetIndexParameters().Length != 0)
                        continue;

                    if (!IsDestinationMemberName(property.Name) &&
                        !(depth < 2 && ShouldInspectNestedTransitMember(property.Name)))
                        continue;

                    object value;
                    try { value = property.GetValue(instance, null); }
                    catch { continue; }

                    if (value == null)
                        continue;

                    if (IsDestinationMemberName(property.Name))
                    {
                        var text = RuntimeValue.Text(value);
                        if (!string.IsNullOrWhiteSpace(text))
                            return text;
                    }

                    var nested = FindNestedDestination(value, depth + 1);
                    if (!string.IsNullOrWhiteSpace(nested))
                        return nested;
                }
            }
            catch { }

            return null;
        }

        private static bool IsDestinationMemberName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return false;

            var compact = name.Replace("_", string.Empty);
            return compact.IndexOf("destinationlocation", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   compact.IndexOf("destinationmap", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   compact.IndexOf("targetlocation", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   compact.IndexOf("targetmap", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   compact.IndexOf("transitdestination", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   compact.IndexOf("transitiondestination", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool ShouldInspectNestedTransitMember(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return false;

            return name.IndexOf("setting", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("data", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("config", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("transit", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("transition", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("point", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("location", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string ReadDestination(object instance)
        {
            if (instance != null)
            {
                try
                {
                    var typeName = instance.GetType().Name ?? string.Empty;
                    if (typeName.IndexOf("TransitParameters", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        (ReadMember(instance, "description") != null && ReadMember(instance, "target") != null))
                    {
                        var target = ReadString(instance, "target", "Target");
                        if (!string.IsNullOrWhiteSpace(target))
                            return target;
                    }
                }
                catch { }
            }

            return ReadString(instance,
                "destinationLocation", "DestinationLocation",
                "destinationLocationId", "DestinationLocationId", "DestinationLocationID",
                "targetLocation", "TargetLocation",
                "targetLocationId", "TargetLocationId", "TargetLocationID",
                "destinationMap", "DestinationMap",
                "destinationMapId", "DestinationMapId", "DestinationMapID",
                "targetMap", "TargetMap",
                "targetMapId", "TargetMapId", "TargetMapID");
        }

        private static bool TryGetPosition(object instance, out Vector3 position)
        {
            position = Vector3.zero;
            if (instance == null)
                return false;

            try
            {
                if (instance is Component component)
                {
                    position = component.transform.position;
                    return true;
                }

                if (instance is GameObject gameObject)
                {
                    position = gameObject.transform.position;
                    return true;
                }

                var transform = ReadMember(instance, "transform") ?? ReadMember(instance, "Transform");
                if (transform is Transform t)
                {
                    position = t.position;
                    return true;
                }

                var direct = ReadMember(instance, "Position") ?? ReadMember(instance, "position");
                if (direct is Vector3 vector)
                {
                    position = vector;
                    return true;
                }

                var x = ReadNumber(instance, "x", "X");
                var y = ReadNumber(instance, "y", "Y");
                var z = ReadNumber(instance, "z", "Z");
                if (Math.Abs(x) > 0.001f || Math.Abs(y) > 0.001f || Math.Abs(z) > 0.001f)
                {
                    position = new Vector3(x, y, z);
                    return true;
                }
            }
            catch { }

            return false;
        }

        private static float ReadNumber(object instance, params string[] names)
        {
            if (instance == null)
                return 0f;

            for (var i = 0; i < names.Length; i++)
            {
                try
                {
                    var value = ReadMember(instance, names[i]);
                    if (value == null)
                        continue;
                    return Convert.ToSingle(value);
                }
                catch { }
            }

            return 0f;
        }

        private static object UnwrapKeyValuePair(object value)
        {
            if (value == null)
                return null;

            try
            {
                var type = value.GetType();
                if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(KeyValuePair<,>))
                    return ReadMember(value, "Value");
            }
            catch { }

            return value;
        }

        private static bool ContainsTransitWord(string value)
        {
            return !string.IsNullOrWhiteSpace(value) &&
                   (value.IndexOf("transit", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    value.IndexOf("transition", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static void DumpControllerShape(object controller, MethodBase sourceMethod)
        {
            if (controller == null)
                return;

            try
            {
                var builder = new StringBuilder(8192);
                builder.AppendLine("=== ImpactCue SPT 5.0.0 Runtime Audit ===");
                builder.AppendLine("UTC: " + DateTime.UtcNow.ToString("O"));
                builder.AppendLine("Init hook: " +
                    (sourceMethod != null
                        ? sourceMethod.DeclaringType?.FullName + "." + sourceMethod.Name
                        : "GameWorld fallback"));
                builder.AppendLine("Controller: " + controller.GetType().AssemblyQualifiedName);
                builder.AppendLine("Transit records: " + TransitRecordsInternal.Count);
                builder.AppendLine();

                var type = controller.GetType();
                builder.AppendLine("[Fields]");
                var fields = type.GetFields(AnyInstance);
                for (var i = 0; i < fields.Length && i < 128; i++)
                    builder.AppendLine(fields[i].Name + " : " + fields[i].FieldType.FullName);

                builder.AppendLine();
                builder.AppendLine("[Properties]");
                var properties = type.GetProperties(AnyInstance);
                for (var i = 0; i < properties.Length && i < 128; i++)
                    builder.AppendLine(properties[i].Name + " : " + properties[i].PropertyType.FullName);

                builder.AppendLine();
                builder.AppendLine("[Methods]");
                var methods = type.GetMethods(AnyInstance);
                for (var i = 0; i < methods.Length && i < 160; i++)
                {
                    var method = methods[i];
                    builder.Append(method.Name).Append("(");
                    var parameters = method.GetParameters();
                    for (var p = 0; p < parameters.Length; p++)
                    {
                        if (p > 0) builder.Append(", ");
                        builder.Append(parameters[p].ParameterType.Name);
                    }
                    builder.AppendLine(")");
                }

                builder.AppendLine();
                builder.AppendLine("[Transit Records]");
                for (var i = 0; i < TransitRecordsInternal.Count; i++)
                {
                    var record = TransitRecordsInternal[i];
                    builder.Append("#").Append(i)
                        .Append(" member=").Append(record.SourceMember)
                        .Append(" type=").Append(record.Point?.GetType().FullName ?? "<null>")
                        .Append(" id=").Append(record.Identifier)
                        .Append(" destination=").Append(record.Destination)
                        .Append(" description=").Append(record.Description)
                        .Append(" position=")
                        .Append(record.Position.x.ToString("0.###")).Append(",")
                        .Append(record.Position.y.ToString("0.###")).Append(",")
                        .Append(record.Position.z.ToString("0.###"))
                        .AppendLine();
                }

                var assemblyPath = Assembly.GetExecutingAssembly().Location;
                var directory = Path.GetDirectoryName(assemblyPath) ?? string.Empty;
                var path = Path.Combine(directory, "ImpactCue-Runtime-Audit.txt");
                File.WriteAllText(path, builder.ToString(), Encoding.UTF8);

                Plugin.Log?.LogInfo("ImpactCue runtime audit written: " + path);
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("ImpactCue runtime audit dump failed: " + ex.Message);
            }
        }

        private sealed class ReferenceComparer : IEqualityComparer<object>
        {
            internal static readonly ReferenceComparer Instance = new ReferenceComparer();
            public new bool Equals(object x, object y) => ReferenceEquals(x, y);
            public int GetHashCode(object obj) => obj == null ? 0 : RuntimeHelpers.GetHashCode(obj);
        }
    }
}
