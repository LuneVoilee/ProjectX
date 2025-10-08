#region

using System.Reflection;
using UnityEngine;

#endregion

namespace Tools.Attribute
{
    /// <summary>
    ///     自动字段限制的工具类
    /// </summary>
    public static class AutoClampUtility
    {
        public static void ClampFields(object target)
        {
            var fields = target.GetType()
                .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            foreach (var field in fields)
            {
                var clampMinAttr = field.GetCustomAttribute<AutoMinAttribute>();
                if (clampMinAttr != null)
                {
                    if (field.FieldType == typeof(int))
                    {
                        int value = (int)field.GetValue(target);
                        if (value < clampMinAttr.Min)
                            field.SetValue(target, (int)clampMinAttr.Min);
                    }
                    else if (field.FieldType == typeof(float))
                    {
                        float value = (float)field.GetValue(target);
                        if (value < clampMinAttr.Min)
                            field.SetValue(target, clampMinAttr.Min);
                    }
                }

                var clampMaxAttr = field.GetCustomAttribute<AutoMaxAttribute>();
                if (clampMaxAttr != null)
                {
                    if (field.FieldType == typeof(int))
                    {
                        int value = (int)field.GetValue(target);
                        if (value > clampMaxAttr.Max)
                            field.SetValue(target, (int)clampMaxAttr.Max);
                    }
                    else if (field.FieldType == typeof(float))
                    {
                        float value = (float)field.GetValue(target);
                        if (value > clampMaxAttr.Max)
                            field.SetValue(target, clampMaxAttr.Max);
                    }
                }
            }
        }
    }

    public class AutoMinAttribute : PropertyAttribute
    {
        public float Min { get; }

        public AutoMinAttribute(float min)
        {
            Min = min;
        }
    }

    public class AutoMaxAttribute : PropertyAttribute
    {
        public float Max { get; }

        public AutoMaxAttribute(float max)
        {
            Max = max;
        }
    }
}