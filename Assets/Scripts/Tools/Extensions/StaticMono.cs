#region

using UnityEngine;

#endregion

namespace Tools.Extensions
{
    public class StaticMono<T> : MonoBehaviour where T : MonoBehaviour
    {
        private static T m_Instance;

        public static T Instance
        {
            get
            {
                if (m_Instance == null)
                {
                    m_Instance = FindFirstObjectByType<T>();
                    if (m_Instance == null)
                    {
                        var go = new GameObject(typeof(T).Name);
                        m_Instance = go.AddComponent<T>();
                    }
                }

                return m_Instance;
            }
        }
    }
}