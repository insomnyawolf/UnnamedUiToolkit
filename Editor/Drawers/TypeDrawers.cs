using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace UnnamedUiToolkit
{
    internal static class TypeDrawers
    {
        private static readonly List<TypeDrawer> Drawers = new();

        static TypeDrawers()
        {
            foreach (var type in TypeCache.GetTypesDerivedFrom<TypeDrawer>())
            {
                if (type.IsAbstract || type.ContainsGenericParameters) continue;

                try
                {
                    Drawers.Add((TypeDrawer)Activator.CreateInstance(type, nonPublic: true));
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }
        }

        public static TypeDrawer[] FindAll(Type type)
        {
            return Drawers.Where(drawer => drawer.TargetType.IsAssignableFrom(type)).ToArray();
        }
    }
}
