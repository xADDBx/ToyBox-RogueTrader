using System.Reflection;
using System.Runtime.CompilerServices;
using ToyBox.Infrastructure.Utilities;
using UnityEngine;

namespace ToyBox.Infrastructure.Inspector;

public static class InspectorTraverser {
    public static readonly IComparer<string> Sorter = new NaturalSortComparer(StringComparison.CurrentCultureIgnoreCase);
    public static InspectorNode BuildRoot(object obj) {
        var type = obj?.GetType() ?? typeof(object);
        return new InspectorNode("root", "", type, obj, null, "");
    }
    internal static void BuildChildren(InspectorNode node) {
        BuildChildrenInternal(node);
        node.Children.Sort((a, b) => {
            return Sorter.Compare(a.NameText, b.NameText);
        });
    }
    private static void BuildChildrenInternal(InspectorNode node) {
        node.Children = [];

        if (node.IsNull) {
            return;
        }

        if (ToyBoxReflectionHelper.PrimitiveTypes.Contains(node.ConcreteType) || node.ConcreteType.IsEnum) {
            return;
        }

        if (node.IsEnumerable) {
            Type? elementType = null;
            var collectionType = node.ConcreteType;
            if (collectionType.IsArray) {
                elementType = collectionType.GetElementType()!;
            } else {
                var genericEnumerable = collectionType
                    .GetInterfaces()
                    .FirstOrDefault(i =>
                        i.IsGenericType &&
                        i.GetGenericTypeDefinition() == typeof(IEnumerable<>));
                if (genericEnumerable != null) {
                    elementType = genericEnumerable.GetGenericArguments()[0];
                }
            }
            int index = 0;
            foreach (var element in node.AsEnumerableSafe()) {
                var childNode = new InspectorNode("<item_" + index + ">", node.Path, element?.GetType() ?? elementType ?? typeof(object), element, node, InspectorNode.EnumerableItemPrefix);
                node.Children.Add(childNode);
                index++;
            }
            if (!Settings.ToggleInspectorShowFieldsOnEnumerable) {
                return;
            }
        }

        if (node.Value is GameObject go) {
            int index = 0;
            foreach (var comp in go.GetComponents<Component>()) {
                var childNode = new InspectorNode("<component_" + index + ">", node.Path, comp?.GetType() ?? typeof(Component), comp, node, InspectorNode.GameObjectComponentPrefix);
                node.Children.Add(childNode);
                index++;
            }
            foreach (Transform child in go.transform) {
                var child2 = child.gameObject;
                var childNode = new InspectorNode("<child_" + index + ">", node.Path, child2?.GetType() ?? typeof(GameObject), child2, node, InspectorNode.GameObjectChildPrefix);
                node.Children.Add(childNode);
                index++;
            }
            return;
        }

        foreach (var field in ToyBoxReflectionHelper.GetFieldsIncludingBase(node.ConcreteType, Settings.ToggleInspectorShowStaticMembers)) {
            var isCompilerGenerated = field.GetCustomAttribute<CompilerGeneratedAttribute>() != null;
            if (isCompilerGenerated && !Settings.ToggleInspectorShowCompilerGeneratedFields) {
                continue;
            }
            object? fieldValue;
            if (field.IsStatic) {
                fieldValue = field.GetValue(null);
            } else {
                fieldValue = field.GetValue(node.Value);
            }
            var childNode = new InspectorNode(field.Name, node.Path, field.FieldType, fieldValue, node, InspectorNode.FieldPrefix, field.IsStatic, field.IsPublic, field.IsPrivate, isCompilerGenerated);
            node.Children.Add(childNode);
        }

        foreach (var prop in ToyBoxReflectionHelper.GetPropertiesIncludingBase(node.ConcreteType, Settings.ToggleInspectorShowStaticMembers)) {
            var getter = prop.GetMethod;
            object? propValue = null;
            Exception? exception = null;
            try {
                if (getter.IsStatic) {
                    propValue = getter.Invoke(null, null);
                } else {
                    propValue = getter.Invoke(node.Value, null);
                }
            } catch (Exception ex) {
                exception = ex;
            }
            var childNode = new InspectorNode(prop.Name, node.Path, prop.PropertyType, propValue, node, InspectorNode.PropertyPrefix, getter.IsStatic, getter.IsPublic, getter.IsPrivate) {
                Exception = exception
            };
            node.Children.Add(childNode);
        }
    }
}
