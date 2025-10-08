#region

using UnityEngine;

#endregion

namespace Tools.Extensions
{
    public static class GameObjectExtension
    {
        public static bool TryGetComponentInChildren<T>
            (this GameObject gameObject, out T component) where T : Component
        {
            component = gameObject.GetComponentInChildren<T>();
            return component;
        }
    }
}