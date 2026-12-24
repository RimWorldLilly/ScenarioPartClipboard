using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ScenarioPartClipboard
{
    [StaticConstructorOnStartup]
    public static class Bootstrap
    {
        static Bootstrap()
        {
            new Harmony("chatgpt.scenariopartclipboard").PatchAll();
            Log.Message("[Scenario Part Clipboard] Loaded. Per-part scenario editor controls registered.");
        }
    }

    [HarmonyPatch]
    internal static class ScenarioEditorContextPatch
    {
        private static Scenario currentScenario;

        private static MethodBase TargetMethod()
        {
            Type scenarioUi = AccessTools.TypeByName("RimWorld.ScenarioUI");
            MethodBase method = scenarioUi == null
                ? null
                : AccessTools.Method(scenarioUi, "DrawScenarioEditInterface");
            if (method == null)
                Log.Error("[Scenario Part Clipboard] Could not find ScenarioUI.DrawScenarioEditInterface.");
            return method;
        }

        private static void Prefix(object[] __args, out Scenario __state)
        {
            ScenarioPartDragState.BeginFrame();
            __state = currentScenario;
            currentScenario = null;
            foreach (object argument in __args)
            {
                currentScenario = argument as Scenario;
                if (currentScenario != null)
                    break;
            }
        }

        private static void Postfix(Scenario __state)
        {
            ScenarioPartDragState.CompletePendingDrop(currentScenario);
            if (Input.GetMouseButtonUp(0))
                ScenarioPartDragState.Cancel();
            currentScenario = __state;
        }

        internal static Scenario CurrentScenario
        {
            get { return currentScenario; }
        }
    }

    [HarmonyPatch(typeof(Listing_ScenEdit), "GetScenPartRect")]
    internal static class ScenarioPartHeaderControlsPatch
    {
        private static readonly FieldInfo ScenarioPartsField = AccessTools.Field(typeof(Scenario), "parts");

        private static readonly Color DraggedPartFill = new Color(0.12f, 0.42f, 0.78f, 0.24f);
        private static readonly Color DraggedPartOutline = new Color(0.35f, 0.72f, 1f, 0.95f);
        private static readonly Color DraggedHandleColor = new Color(0.45f, 0.86f, 1f, 1f);
        private static readonly Color DropMarkerFill = new Color(1f, 0.68f, 0.12f, 1f);
        private static readonly Color DropMarkerOutline = new Color(1f, 0.9f, 0.48f, 1f);

        private static void Postfix(ScenPart __0, Rect __result)
        {
            Scenario scenario = ScenarioEditorContextPatch.CurrentScenario;
            if (scenario == null)
                return;

            List<ScenPart> parts = GetParts(scenario);
            if (parts == null || !parts.Contains(__0))
                return;

            // GetScenPartRect returns only the right half of the complete row.
            // Reconstruct the full row so drag feedback covers the source and target clearly.
            Rect rowRect = new Rect(
                __result.x - __result.width,
                __result.y,
                __result.width * 2f,
                __result.height);
            bool isDraggedPart = ScenarioPartDragState.IsDraggingPart(__0, scenario);
            if (isDraggedPart)
            {
                Widgets.DrawBoxSolidWithOutline(
                    rowRect,
                    DraggedPartFill,
                    DraggedPartOutline,
                    2);
            }

            const float buttonSize = 20f;
            const float buttonGap = 2f;
            float controlsLeft = rowRect.x + 72f;
            Rect dragRect = new Rect(controlsLeft, __result.y + 2f, buttonSize, buttonSize);
            Rect copyRect = new Rect(dragRect.xMax + buttonGap, dragRect.y, buttonSize, buttonSize);
            Rect pasteRect = new Rect(copyRect.xMax + buttonGap, dragRect.y, buttonSize, buttonSize);
            Rect duplicateRect = new Rect(pasteRect.xMax + buttonGap, dragRect.y, buttonSize, buttonSize);

            if (Widgets.ButtonImage(copyRect, TexButton.Copy, true, "Copy scenario part"))
                ScenarioPartClipboardActions.Copy(__0);

            if (Widgets.ButtonImage(pasteRect, TexButton.Paste, true, "Paste scenario part below"))
                ScenarioPartClipboardActions.PasteAfter(__0, scenario);

            if (Widgets.ButtonImage(duplicateRect, TexButton.NewItem, true, "Duplicate scenario part"))
                ScenarioPartClipboardActions.DuplicateAfter(__0, scenario);

            if (scenario.CanReorder(__0, ReorderDirection.Up) ||
                scenario.CanReorder(__0, ReorderDirection.Down))
            {
                Widgets.DraggableResult dragResult = Widgets.ButtonImageDraggable(
                    dragRect,
                    TexButton.DragHash,
                    isDraggedPart ? DraggedHandleColor : Color.white);
                if (dragResult == Widgets.DraggableResult.Dragged)
                    ScenarioPartDragState.Begin(__0, scenario);
            }

            // Hover feedback is evaluated for every scenario row, including rows that
            // cannot themselves be reordered, so they can still be valid drop targets.
            if (ScenarioPartDragState.IsDraggingIn(scenario) &&
                !isDraggedPart)
            {
                Event currentEvent = Event.current;
                bool mouseHeld = Input.GetMouseButton(0);
                bool mouseReleased = Input.GetMouseButtonUp(0);
                if ((mouseHeld || mouseReleased) &&
                    currentEvent != null &&
                    rowRect.Contains(currentEvent.mousePosition))
                {
                    bool afterTarget = currentEvent.mousePosition.y >= rowRect.center.y;
                    ScenarioPartDragState.SetHoverTarget(__0, scenario, afterTarget);

                    bool markerAfterTarget;
                    if (ScenarioPartDragState.IsHoverTarget(__0, scenario, out markerAfterTarget))
                    {
                        const float markerHeight = 4f;
                        float markerY = markerAfterTarget
                            ? rowRect.yMax - markerHeight / 2f
                            : rowRect.y - markerHeight / 2f;
                        Rect markerRect = new Rect(
                            rowRect.x,
                            markerY,
                            rowRect.width,
                            markerHeight);
                        Widgets.DrawBoxSolidWithOutline(
                            markerRect,
                            DropMarkerFill,
                            DropMarkerOutline,
                            1);
                    }

                    if (mouseReleased)
                        ScenarioPartDragState.QueueDropOn(__0, scenario, afterTarget);
                }
            }
        }

        internal static List<ScenPart> GetParts(Scenario scenario)
        {
            if (ScenarioPartsField == null)
                throw new MissingFieldException(typeof(Scenario).FullName, "parts");
            return (List<ScenPart>)ScenarioPartsField.GetValue(scenario);
        }
    }

    internal static class ScenarioPartDragState
    {
        private static ScenPart draggedPart;
        private static Scenario draggedScenario;
        private static ScenPart hoveredTarget;
        private static bool hoverAfterTarget;
        private static ScenPart pendingTarget;
        private static bool pendingAfterTarget;

        internal static bool IsDragging
        {
            get { return draggedPart != null; }
        }

        internal static void BeginFrame()
        {
            hoveredTarget = null;
            hoverAfterTarget = false;

            // Recover cleanly if the editor loses focus while the mouse button is held.
            if (IsDragging && !Input.GetMouseButton(0) && !Input.GetMouseButtonUp(0))
                Cancel();
        }

        internal static bool IsDraggingIn(Scenario scenario)
        {
            return draggedPart != null && draggedScenario == scenario;
        }

        internal static bool IsDraggingPart(ScenPart part, Scenario scenario)
        {
            return IsDraggingIn(scenario) && draggedPart == part;
        }

        internal static bool IsHoverTarget(ScenPart part, Scenario scenario, out bool afterTarget)
        {
            afterTarget = hoverAfterTarget;
            return hoveredTarget == part && draggedScenario == scenario;
        }

        internal static void SetHoverTarget(ScenPart target, Scenario scenario, bool afterTarget)
        {
            if (!IsDraggingIn(scenario) || target == draggedPart)
                return;

            hoveredTarget = target;
            hoverAfterTarget = afterTarget;
        }

        internal static void Begin(ScenPart part, Scenario scenario)
        {
            draggedPart = part;
            draggedScenario = scenario;
            hoveredTarget = null;
            hoverAfterTarget = false;
        }

        internal static void QueueDropOn(ScenPart target, Scenario scenario, bool afterTarget)
        {
            if (draggedPart == null || draggedScenario != scenario)
            {
                Cancel();
                return;
            }

            pendingTarget = target;
            pendingAfterTarget = afterTarget;
        }

        internal static void CompletePendingDrop(Scenario scenario)
        {
            if (pendingTarget == null)
                return;

            if (draggedPart == null || draggedScenario != scenario || draggedPart == pendingTarget)
            {
                Cancel();
                return;
            }

            List<ScenPart> parts = ScenarioPartHeaderControlsPatch.GetParts(scenario);
            int sourceIndex = parts.IndexOf(draggedPart);
            int targetIndex = parts.IndexOf(pendingTarget);
            if (sourceIndex < 0 || targetIndex < 0)
            {
                Cancel();
                return;
            }

            int destinationIndex = targetIndex + (pendingAfterTarget ? 1 : 0);
            if (sourceIndex < destinationIndex)
                destinationIndex--;

            while (sourceIndex < destinationIndex &&
                   scenario.CanReorder(draggedPart, ReorderDirection.Down))
            {
                scenario.Reorder(draggedPart, ReorderDirection.Down);
                sourceIndex++;
            }

            while (sourceIndex > destinationIndex &&
                   scenario.CanReorder(draggedPart, ReorderDirection.Up))
            {
                scenario.Reorder(draggedPart, ReorderDirection.Up);
                sourceIndex--;
            }

            Cancel();
        }

        internal static void Cancel()
        {
            draggedPart = null;
            draggedScenario = null;
            hoveredTarget = null;
            hoverAfterTarget = false;
            pendingTarget = null;
            pendingAfterTarget = false;
        }
    }

    internal static class ScenarioPartClipboardActions
    {
        private static ScenPart clipboardPart;

        internal static void Copy(ScenPart source)
        {
            clipboardPart = ClonePart(source);
            if (clipboardPart != null)
                Messages.Message("Scenario part copied.", MessageTypeDefOf.PositiveEvent, false);
        }

        internal static void PasteAfter(ScenPart target, Scenario scenario)
        {
            if (clipboardPart == null)
            {
                Messages.Message("Clipboard is empty. Copy a scenario part first.",
                    MessageTypeDefOf.RejectInput, false);
                return;
            }

            InsertAfter(target, ClonePart(clipboardPart), scenario);
        }

        internal static void DuplicateAfter(ScenPart target, Scenario scenario)
        {
            InsertAfter(target, ClonePart(target), scenario);
        }

        private static void InsertAfter(ScenPart target, ScenPart part, Scenario scenario)
        {
            if (part == null || scenario == null)
                return;

            List<ScenPart> parts = ScenarioPartHeaderControlsPatch.GetParts(scenario);
            if (parts == null)
                return;

            int index = parts.IndexOf(target);
            if (index < 0)
                return;

            parts.Insert(index + 1, part);
        }

        private static ScenPart ClonePart(ScenPart source)
        {
            if (source == null)
                return null;

            try
            {
                ScenPart clone = (ScenPart)Activator.CreateInstance(source.GetType(), true);
                Dictionary<object, object> visited =
                    new Dictionary<object, object>(ReferenceEqualityComparer.Instance);
                visited[source] = clone;
                CopyFields(source, clone, visited);
                return clone;
            }
            catch (Exception exception)
            {
                Log.Warning("[Scenario Part Clipboard] Could not deep-clone " +
                            source.GetType().FullName + ": " + exception);
                Messages.Message("This scenario part could not be cloned. Check Player.log.",
                    MessageTypeDefOf.RejectInput, false);
                return null;
            }
        }

        private static void CopyFields(
            object source,
            object target,
            Dictionary<object, object> visited)
        {
            for (Type type = source.GetType();
                 type != null && type != typeof(object);
                 type = type.BaseType)
            {
                FieldInfo[] fields = type.GetFields(
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic |
                    BindingFlags.DeclaredOnly);

                foreach (FieldInfo field in fields)
                {
                    if (field.IsStatic)
                        continue;

                    object value = field.GetValue(source);
                    object cloneValue = DeepClone(value, visited);
                    try
                    {
                        field.SetValue(target, cloneValue);
                    }
                    catch (Exception exception)
                    {
                        throw new InvalidOperationException(
                            "Could not copy field " + type.FullName + "." + field.Name, exception);
                    }
                }
            }
        }

        private static object DeepClone(object value, Dictionary<object, object> visited)
        {
            if (value == null)
                return null;

            Type type = value.GetType();
            if (IsSharedReference(value, type))
                return value;

            if (type.IsPrimitive || type.IsEnum || type == typeof(string) ||
                type == typeof(decimal) || type == typeof(DateTime) ||
                type == typeof(TimeSpan) || type == typeof(Guid) ||
                value is Type || typeof(Delegate).IsAssignableFrom(type) ||
                typeof(MemberInfo).IsAssignableFrom(type) || type.IsPointer)
                return value;

            object existing;
            if (!type.IsValueType && visited.TryGetValue(value, out existing))
                return existing;

            Array array = value as Array;
            if (array != null)
                return CloneArray(array, visited);

            IDictionary dictionary = value as IDictionary;
            if (dictionary != null)
                return CloneDictionary(dictionary, visited);

            IList list = value as IList;
            if (list != null)
                return CloneList(list, visited);

            Type collectionInterface = FindGenericInterface(type, typeof(ICollection<>));
            if (collectionInterface != null && value is IEnumerable)
                return CloneGenericCollection((IEnumerable)value, type, collectionInterface, visited);

            string valueNamespace = type.Namespace ?? string.Empty;
            if (valueNamespace == "System" ||
                valueNamespace.StartsWith("System.", StringComparison.Ordinal))
                return value;

            // For ordinary mod-owned data objects, begin with a shallow instance
            // copy, then recursively replace each instance field. A visited map
            // preserves cycles and shared-object relationships within the clone.
            object clone = MemberwiseCloneMethod.Invoke(value, null);
            if (!type.IsValueType)
                visited[value] = clone;
            CopyFields(value, clone, visited);
            return clone;
        }

        private static readonly MethodInfo MemberwiseCloneMethod =
            typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);

        private static bool IsSharedReference(object value, Type type)
        {
            if (type.IsValueType)
                return false;

            if (value is UnityEngine.Object ||
                value is Def ||
                value is Thing ||
                value is ThingComp ||
                value is Map ||
                value is Game ||
                value is World ||
                value is WorldObject ||
                value is Scenario ||
                value is Faction ||
                value is Assembly)
                return true;

            string ns = type.Namespace ?? string.Empty;
            // Verse/RimWorld engine objects are runtime-owned. Defs, Things,
            // components and world/map state must remain references, not clones.
            if (ns == "Verse" || ns.StartsWith("Verse.", StringComparison.Ordinal) ||
                ns == "RimWorld" || ns.StartsWith("RimWorld.", StringComparison.Ordinal) ||
                ns.StartsWith("UnityEngine", StringComparison.Ordinal))
                return true;

            return false;
        }

        private static Array CloneArray(Array source, Dictionary<object, object> visited)
        {
            int rank = source.Rank;
            int[] lengths = new int[rank];
            int[] lowerBounds = new int[rank];
            for (int i = 0; i < rank; i++)
            {
                lengths[i] = source.GetLength(i);
                lowerBounds[i] = source.GetLowerBound(i);
            }

            Array clone = rank == 1 && lowerBounds[0] == 0
                ? Array.CreateInstance(source.GetType().GetElementType(), lengths[0])
                : Array.CreateInstance(source.GetType().GetElementType(), lengths, lowerBounds);
            visited[source] = clone;
            if (source.Length == 0)
                return clone;

            int[] indices = (int[])lowerBounds.Clone();
            while (true)
            {
                clone.SetValue(DeepClone(source.GetValue(indices), visited), indices);

                int dimension = rank - 1;
                while (dimension >= 0)
                {
                    indices[dimension]++;
                    if (indices[dimension] <= source.GetUpperBound(dimension))
                        break;
                    indices[dimension] = source.GetLowerBound(dimension);
                    dimension--;
                }

                if (dimension < 0)
                    break;
            }

            return clone;
        }

        private static IDictionary CloneDictionary(
            IDictionary source,
            Dictionary<object, object> visited)
        {
            IDictionary clone;
            try
            {
                clone = (IDictionary)Activator.CreateInstance(source.GetType(), true);
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException(
                    "Could not create dictionary type " + source.GetType().FullName, exception);
            }

            visited[source] = clone;
            foreach (DictionaryEntry entry in source)
                clone.Add(DeepClone(entry.Key, visited), DeepClone(entry.Value, visited));
            return clone;
        }

        private static IList CloneList(IList source, Dictionary<object, object> visited)
        {
            IList clone;
            try
            {
                clone = (IList)Activator.CreateInstance(source.GetType(), true);
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException(
                    "Could not create list type " + source.GetType().FullName, exception);
            }

            visited[source] = clone;
            foreach (object item in source)
                clone.Add(DeepClone(item, visited));
            return clone;
        }

        private static object CloneGenericCollection(
            IEnumerable source,
            Type collectionType,
            Type collectionInterface,
            Dictionary<object, object> visited)
        {
            object clone;
            try
            {
                clone = Activator.CreateInstance(collectionType, true);
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException(
                    "Could not create collection type " + collectionType.FullName, exception);
            }

            visited[source] = clone;
            MethodInfo add = collectionInterface.GetMethod("Add");
            if (add == null)
                throw new InvalidOperationException("Collection has no Add method: " + collectionType.FullName);

            foreach (object item in source)
                add.Invoke(clone, new[] { DeepClone(item, visited) });
            return clone;
        }

        private static Type FindGenericInterface(Type type, Type genericDefinition)
        {
            if (type.IsGenericType && type.GetGenericTypeDefinition() == genericDefinition)
                return type;

            Type[] interfaces = type.GetInterfaces();
            for (int i = 0; i < interfaces.Length; i++)
            {
                Type candidate = interfaces[i];
                if (candidate.IsGenericType && candidate.GetGenericTypeDefinition() == genericDefinition)
                    return candidate;
            }

            return null;
        }

        private sealed class ReferenceEqualityComparer : IEqualityComparer<object>
        {
            internal static readonly ReferenceEqualityComparer Instance =
                new ReferenceEqualityComparer();

            public new bool Equals(object x, object y)
            {
                return ReferenceEquals(x, y);
            }

            public int GetHashCode(object obj)
            {
                return RuntimeHelpers.GetHashCode(obj);
            }
        }
    }
}
