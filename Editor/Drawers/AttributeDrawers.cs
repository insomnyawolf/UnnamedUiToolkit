using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace UnnamedUiToolkit
{
    internal static class AttributeDrawers
    {
        private static readonly Dictionary<Type, AttributeDrawer> Drawers = new();

        static AttributeDrawers()
        {
            foreach (var type in TypeCache.GetTypesDerivedFrom<AttributeDrawer>())
            {
                if (type.IsAbstract || type.ContainsGenericParameters) continue;

                try
                {
                    var drawer = (AttributeDrawer)Activator.CreateInstance(type, nonPublic: true);

                    if (!Drawers.TryAdd(drawer.AttributeType, drawer))
                    {
                        Debug.LogWarning($"[UnnamedUiToolkit] '{type.Name}' is ignored, '{drawer.AttributeType.Name}' is already drawn by '{Drawers[drawer.AttributeType].GetType().Name}'.");
                    }
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }
        }

        /// <summary>The drawer of the attribute or of the closest type it inherits from, or null.</summary>
        public static AttributeDrawer Find(Attribute attribute)
        {
            for (var type = attribute.GetType(); type != typeof(Attribute); type = type.BaseType)
            {
                if (Drawers.TryGetValue(type, out var drawer)) return drawer;
            }

            return null;
        }
    }
}
