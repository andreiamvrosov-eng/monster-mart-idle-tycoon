// Атрибуты и перечисления UnityEngine, которые нужны для компиляции игры и uGUI на стенде.
using System;

namespace UnityEngine
{
    [AttributeUsage(AttributeTargets.Field)] public sealed class SerializeField : Attribute { }
    [AttributeUsage(AttributeTargets.Field)] public sealed class SerializeReference : Attribute { }
    public class PropertyAttribute : Attribute { public int order { get; set; } }
    public sealed class AddComponentMenu : Attribute { public AddComponentMenu(string s) { } public AddComponentMenu(string s, int o) { } }
    public sealed class ExecuteAlways : Attribute { }
    public sealed class ExecuteInEditMode : Attribute { }
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
    public sealed class RequireComponent : Attribute { public Type m_Type0, m_Type1, m_Type2; public RequireComponent(Type a) { m_Type0 = a; } public RequireComponent(Type a, Type b) { m_Type0 = a; m_Type1 = b; } public RequireComponent(Type a, Type b, Type c) { m_Type0 = a; m_Type1 = b; m_Type2 = c; } }
    public sealed class DisallowMultipleComponent : Attribute { }
    public class SelectionBaseAttribute : Attribute { }
    public class TooltipAttribute : PropertyAttribute { public TooltipAttribute(string t) { } }
    public class HeaderAttribute : PropertyAttribute { public HeaderAttribute(string t) { } }
    public class SpaceAttribute : PropertyAttribute { public SpaceAttribute() { } public SpaceAttribute(float h) { } }
    public sealed class RangeAttribute : PropertyAttribute { public RangeAttribute(float a, float b) { } }
    public sealed class MinAttribute : PropertyAttribute { public MinAttribute(float a) { } }
    public sealed class TextAreaAttribute : PropertyAttribute { public TextAreaAttribute() { } public TextAreaAttribute(int a, int b) { } }
    public sealed class MultilineAttribute : PropertyAttribute { public MultilineAttribute() { } }
    public sealed class HideInInspector : Attribute { }
    public sealed class ContextMenu : Attribute { public ContextMenu(string s) { } }
    public sealed class HelpURLAttribute : Attribute { public HelpURLAttribute(string s) { } }
    public sealed class DefaultExecutionOrder : Attribute { public int order { get; } public DefaultExecutionOrder(int o) { order = o; } }
    public sealed class CreateAssetMenuAttribute : Attribute { public string menuName { get; set; } public string fileName { get; set; } public int order { get; set; } }
    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad, AfterAssembliesLoaded, BeforeSplashScreen, SubsystemRegistration }
    [AttributeUsage(AttributeTargets.Method)]
    public class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeLoadType loadType { get; } public RuntimeInitializeOnLoadMethodAttribute() { } public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { loadType = t; } }

    [Flags] public enum HideFlags { None = 0, HideInHierarchy = 1, HideInInspector = 2, DontSaveInEditor = 4, NotEditable = 8, DontSaveInBuild = 16, DontUnloadUnusedAsset = 32, DontSave = 52, HideAndDontSave = 61 }
    public enum RuntimePlatform { OSXEditor = 0, OSXPlayer = 1, WindowsPlayer = 2, WindowsEditor = 7, IPhonePlayer = 8, Android = 11, LinuxPlayer = 13, LinuxEditor = 16, WebGLPlayer = 17, tvOS = 31, Switch = 32 }
    public enum SystemLanguage { Afrikaans, Arabic, Basque, Belarusian, Bulgarian, Catalan, Chinese, Czech, Danish, Dutch, English, Estonian, Faroese, Finnish, French, German, Greek, Hebrew, Hungarian, Icelandic, Indonesian, Italian, Japanese, Korean, Latvian, Lithuanian, Norwegian, Polish, Portuguese, Romanian, Russian, SerboCroatian, Slovak, Slovenian, Spanish, Swedish, Thai, Turkish, Ukrainian, Vietnamese, ChineseSimplified, ChineseTraditional, Hindi, Unknown }
    public enum ScreenOrientation { Portrait = 1, PortraitUpsideDown = 2, LandscapeLeft = 3, LandscapeRight = 4, AutoRotation = 5 }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum HorizontalWrapMode { Wrap, Overflow }
    public enum VerticalWrapMode { Truncate, Overflow }
    public enum FontStyle { Normal, Bold, Italic, BoldAndItalic }
    public enum NetworkReachability { NotReachable, ReachableViaCarrierDataNetwork, ReachableViaLocalAreaNetwork }
    public enum LogType { Error, Assert, Warning, Log, Exception }
    public enum Space { World, Self }
    public enum SendMessageOptions { RequireReceiver, DontRequireReceiver }
    public enum FindObjectsSortMode { None, InstanceID }
    public enum FindObjectsInactive { Exclude, Include }
}

namespace UnityEngine.Serialization
{
    [AttributeUsage(AttributeTargets.Field, AllowMultiple = true)] public class FormerlySerializedAsAttribute : Attribute { public FormerlySerializedAsAttribute(string s) { } }
}
namespace UnityEngine.Scripting
{
    [AttributeUsage(AttributeTargets.All)] public class PreserveAttribute : Attribute { }
}
namespace UnityEngine.Internal
{
    public class ExcludeFromDocsAttribute : Attribute { }
    public class DefaultValueAttribute : Attribute { public DefaultValueAttribute(string s) { } }
}
namespace UnityEngine.Bindings
{
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] internal class VisibleToOtherModulesAttribute : Attribute { public VisibleToOtherModulesAttribute(params string[] m) { } }
}
namespace UnityEngine.Assertions
{
    public static class Assert
    {
        public static void IsTrue(bool c) { if (!c) Debug.LogError("Assert failed"); }
        public static void IsTrue(bool c, string m) { if (!c) Debug.LogError(m); }
        public static void IsNotNull(object o, string m = null) { if (o == null) Debug.LogError(m ?? "Assert null"); }
        public static void AreEqual(object a, object b) { }
    }
}
namespace UnityEngine.Profiling
{
    public static class Profiler { public static void BeginSample(string n) { } public static void BeginSample(string n, Object o) { } public static void EndSample() { } public static long GetTotalAllocatedMemoryLong() => GC.GetTotalMemory(false); public static bool enabled => false; }
}
namespace Unity.Profiling
{
    public struct ProfilerMarker { public ProfilerMarker(string n) { } public void Begin() { } public void Begin(Object o) { } public void End() { } public AutoScope Auto() => default; public struct AutoScope : IDisposable { public void Dispose() { } } }
}
namespace UnityEngine
{
    public static class UISystemProfilerApi { public enum SampleType { Layout, Render } public static void BeginSample(SampleType t) { } public static void EndSample(SampleType t) { } public static void AddMarker(string n, Object o) { } }
}
