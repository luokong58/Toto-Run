// Offline Roslyn syntax/type check stubs ONLY (outside Assets/, never loaded by Unity).
using System;
using System.Collections;
using System.Collections.Generic;

namespace UnityEngine
{
    public class Object
    {
        public string name;
        public static void Destroy(Object obj) { }
        public static void DestroyImmediate(Object obj) { }
        public static void DontDestroyOnLoad(Object obj) { }
        public static T FindFirstObjectByType<T>() where T : Object { return default(T); }
    }
    public class Component : Object
    {
        public Transform transform { get { return null; } }
        public GameObject gameObject { get { return null; } }
        public string tag;
        public T GetComponent<T>() { return default(T); }
        public T GetComponentInChildren<T>() { return default(T); }
        public T AddComponent<T>() where T : Component { return default(T); }
    }
    public class Behaviour : Component { public bool enabled; }
    public class MonoBehaviour : Behaviour { }
    public class ScriptableObject : Object
    {
        public static T CreateInstance<T>() where T : ScriptableObject { return default(T); }
        public static ScriptableObject CreateInstance(Type t) { return null; }
    }
    [AttributeUsage(AttributeTargets.Class)] public class CreateAssetMenuAttribute : Attribute { public string fileName; public string menuName; }
    [AttributeUsage(AttributeTargets.Field)] public class HeaderAttribute : Attribute { public HeaderAttribute(string h) { } }
    public class GameObject : Object
    {
        public GameObject() { }
        public GameObject(string n) { name = n; }
        public Transform transform { get { return null; } }
        public string tag;
        public bool isStatic;
        public void SetActive(bool a) { }
        public T AddComponent<T>() where T : Component { return default(T); }
        public T GetComponent<T>() { return default(T); }
    }
    public class Transform : Component
    {
        public Vector3 position;
        public Vector3 localPosition;
        public Vector3 localScale;
        public Vector3 localEulerAngles;
        public Quaternion rotation;
        public Quaternion localRotation;
        public void SetParent(Transform p, bool worldPosStays = true) { }
        public void Rotate(float x, float y, float z, Space sp = Space.Self) { }
        public void LookAt(Vector3 t) { }
        public void LookAt(Vector3 t, Vector3 u) { }
    }
    public enum Space { World, Self }
    public class RectTransform : Transform
    {
        public Vector2 anchorMin, anchorMax, offsetMin, offsetMax;
    }
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero { get { return new Vector2(0, 0); } }
        public static Vector2 one { get { return new Vector2(1, 1); } }
        public static Vector2 operator +(Vector2 a, Vector2 b) { return new Vector2(a.x + b.x, a.y + b.y); }
        public static Vector2 operator -(Vector2 a, Vector2 b) { return new Vector2(a.x - b.x, a.y - b.y); }
        public static Vector2 operator *(Vector2 a, float s) { return new Vector2(a.x * s, a.y * s); }
        public static Vector2 operator /(Vector2 a, float s) { return new Vector2(a.x / s, a.y / s); }
        public static float Distance(Vector2 a, Vector2 b) { return 0f; }
    }
    public struct Vector2Int { public int x, y; public Vector2Int(int x, int y) { this.x = x; this.y = y; } }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero { get { return new Vector3(0, 0, 0); } }
        public static Vector3 one { get { return new Vector3(1, 1, 1); } }
        public static Vector3 up { get { return new Vector3(0, 1, 0); } }
        public float sqrMagnitude { get { return x * x + y * y + z * z; } }
        public Vector3 normalized { get { return this; } }
        public static Vector3 operator +(Vector3 a, Vector3 b) { return new Vector3(a.x + b.x, a.y + b.y, a.z + b.z); }
        public static Vector3 operator -(Vector3 a, Vector3 b) { return new Vector3(a.x - b.x, a.y - b.y, a.z - b.z); }
        public static Vector3 operator *(Vector3 a, float s) { return new Vector3(a.x * s, a.y * s, a.z * s); }
        public static Vector3 Cross(Vector3 a, Vector3 b) { return zero; }
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) { return zero; }
    }
    public struct Quaternion
    {
        public static Quaternion identity { get { return default(Quaternion); } }
        public static Quaternion Euler(float x, float y, float z) { return default(Quaternion); }
        public static Quaternion LookRotation(Vector3 f, Vector3 u) { return default(Quaternion); }
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) { return default(Quaternion); }
    }
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white { get { return new Color(1, 1, 1, 1); } }
        public static Color operator *(Color c, float s) { return new Color(c.r * s, c.g * s, c.b * s, c.a); }
    }
    public struct Rect { public Rect(float x, float y, float w, float h) { } }
    public static class Mathf
    {
        public const float PI = 3.1415927f;
        public const float Rad2Deg = 57.29578f;
        public static float Sin(float f) { return (float)Math.Sin(f); }
        public static float Cos(float f) { return (float)Math.Cos(f); }
        public static float Abs(float f) { return Math.Abs(f); }
        public static float Atan2(float y, float x) { return (float)Math.Atan2(y, x); }
        public static float Exp(float p) { return (float)Math.Exp(p); }
        public static float Max(float a, float b) { return Math.Max(a, b); }
        public static int Max(int a, int b) { return Math.Max(a, b); }
        public static int FloorToInt(float f) { return (int)Math.Floor(f); }
        public static float Clamp(float v, float a, float b) { return v < a ? a : (v > b ? b : v); }
        public static int Clamp(int v, int a, int b) { return v < a ? a : (v > b ? b : v); }
        public static float Clamp01(float v) { return Clamp(v, 0f, 1f); }
        public static float Lerp(float a, float b, float t) { return a + (b - a) * Clamp01(t); }
        public static float InverseLerp(float a, float b, float v) { return 0f; }
    }
    public class Shader : Object { public static Shader Find(string n) { return null; } }
    public class Material : Object
    {
        public bool enableInstancing;
        public int renderQueue;
        public Material(Shader s) { }
        public bool HasProperty(string p) { return false; }
        public void SetColor(string p, Color c) { }
        public void SetFloat(string p, float v) { }
        public void SetInt(string p, int v) { }
        public void EnableKeyword(string k) { }
    }
    public class Mesh : Object
    {
        public Rendering.IndexFormat indexFormat;
        public Vector3[] vertices;
        public Vector3[] normals;
        public Vector2[] uv;
        public int[] triangles;
        public void RecalculateBounds() { }
    }
    public class MeshFilter : Component { public Mesh sharedMesh; }
    public class MeshRenderer : Component { public Material sharedMaterial; }
    public class Camera : Behaviour
    {
        public static Camera main;
        public CameraClearFlags clearFlags;
        public Color backgroundColor;
        public float fieldOfView;
        public float farClipPlane;
        public bool orthographic;
        public float orthographicSize;
        public RenderTexture targetTexture;
        public void Render() { }
    }
    public enum CameraClearFlags { SolidColor }
    public class AudioListener : Behaviour { }
    public class AudioClip : Object { }
    public class AudioSource : Behaviour
    {
        public AudioClip clip;
        public bool loop, playOnAwake;
        public float volume;
        public bool isPlaying { get { return false; } }
        public void Play() { }
        public void Pause() { }
        public void UnPause() { }
        public void PlayOneShot(AudioClip c, float v) { }
    }
    public class Light : Behaviour { public LightType type; public Color color; public float intensity; public LightShadows shadows; }
    public enum LightType { Directional }
    public enum LightShadows { Soft }
    public enum FogMode { Linear }
    public static class RenderSettings { public static bool fog; public static FogMode fogMode; public static Color fogColor; public static float fogStartDistance, fogEndDistance; }
    public class RenderTexture : Object { public static RenderTexture active; public RenderTexture(int w, int h, int d) { } }
    public class Texture2D : Object { public Texture2D(int w, int h, TextureFormat f, bool m) { } public void ReadPixels(Rect r, int x, int y) { } public void Apply() { } public byte[] EncodeToPNG() { return new byte[0]; } }
    public enum TextureFormat { RGB24 }
    public class TextAsset : Object { public string text; }
    public class Font : Object { public static Font CreateDynamicFontFromOSFont(string[] names, int size) { return null; } }
    public enum FontStyle { Normal, Bold }
    public enum TextAnchor { UpperLeft, UpperCenter, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, UpperRight }
    public enum HorizontalWrapMode { Wrap }
    public enum VerticalWrapMode { Overflow }
    public class RuntimeAnimatorController : Object { }
    public class Animator : Behaviour
    {
        public RuntimeAnimatorController runtimeAnimatorController;
        public static int StringToHash(string s) { return 0; }
        public void SetInteger(int id, int v) { }
        public void SetFloat(int id, float v) { }
    }
    public struct Keyframe { public Keyframe(float t, float v) { } }
    public class AnimationCurve { public AnimationCurve(params Keyframe[] k) { } }
    public class Motion : Object { }
    public class AnimationClip : Motion { public void SetCurve(string p, Type t, string prop, AnimationCurve c) { } }
    public enum AnimatorControllerParameterType { Float, Int }
    public static class Resources
    {
        public static T Load<T>(string path) where T : Object { return default(T); }
        public static T GetBuiltinResource<T>(string path) where T : Object { return default(T); }
    }
    public static class Time { public static float deltaTime, unscaledTime, timeScale = 1f; }
    public static class Application
    {
        public static string persistentDataPath = "";
        public static bool isBatchMode = false;
        public static void Quit() { }
    }
    public enum FullScreenMode { FullScreenWindow, Windowed }
    public static class Screen { public static void SetResolution(int w, int h, FullScreenMode m) { } }
    public static class QualitySettings { public static string[] names = new string[0]; public static void SetQualityLevel(int i, bool apply) { } public static int GetQualityLevel() { return 0; } }
    public static class Debug { public static void Log(object o) { } public static void LogWarning(object o) { } public static void LogError(object o) { } }
    public enum KeyCode { A, D, W, S, LeftArrow, RightArrow, UpArrow, DownArrow, Space, Escape, Return, KeypadEnter }
    public static class Input { public static bool GetKeyDown(KeyCode k) { return false; } }
    public class YieldInstruction { }
    public class WaitForSeconds : YieldInstruction { public WaitForSeconds(float s) { } }
    public class WaitForSecondsRealtime : YieldInstruction { public WaitForSecondsRealtime(float s) { } }
    public enum RenderMode { ScreenSpaceOverlay }
    public class Canvas : Behaviour { public RenderMode renderMode; public int sortingOrder; }

    namespace Rendering
    {
        public enum BlendMode { SrcAlpha, OneMinusSrcAlpha }
        public enum IndexFormat { UInt32 }
    }
    namespace Events
    {
        public class UnityEvent { public void AddListener(Action a) { } }
        public class UnityEvent<T> { public void AddListener(Action<T> a) { } }
    }
    namespace SceneManagement
    {
        public struct Scene { }
        public static class SceneManager { public static void LoadScene(string name) { } }
    }
    namespace EventSystems
    {
        public class EventSystem : Behaviour { }
        public class StandaloneInputModule : Behaviour { }
    }
    namespace UI
    {
        public class Graphic : Behaviour { public Color color; }
        public class Image : Graphic { }
        public class Text : Graphic
        {
            public Font font; public string text; public int fontSize; public FontStyle fontStyle;
            public TextAnchor alignment; public HorizontalWrapMode horizontalOverflow; public VerticalWrapMode verticalOverflow;
        }
        public class Shadow : Behaviour { public Color effectColor; public Vector2 effectDistance; }
        public struct ColorBlock { public Color normalColor, highlightedColor, pressedColor; }
        public class Selectable : Behaviour { public ColorBlock colors; public Graphic targetGraphic; }
        public class Button : Selectable { public Events.UnityEvent onClick = new Events.UnityEvent(); }
        public class Slider : Selectable
        {
            public float minValue, maxValue, value;
            public RectTransform fillRect, handleRect;
            public Events.UnityEvent<float> onValueChanged = new Events.UnityEvent<float>();
        }
        public class CanvasScaler : Behaviour
        {
            public enum ScaleMode { ScaleWithScreenSize }
            public ScaleMode uiScaleMode; public Vector2 referenceResolution; public float matchWidthOrHeight;
        }
        public class GraphicRaycaster : Behaviour { }
    }
    namespace TestTools
    {
        public class UnityTestAttribute : Attribute { }
    }
}

namespace UnityEditor
{
    using UnityEngine;
    public class EditorApplication { public static bool isPlaying; public static void Exit(int c) { } }
    [AttributeUsage(AttributeTargets.Method)] public class MenuItemAttribute : Attribute { public MenuItemAttribute(string s) { } }
    public static class AssetDatabase
    {
        public static void SaveAssets() { }
        public static void Refresh() { }
        public static void CreateAsset(UnityEngine.Object o, string p) { }
        public static void DeleteAsset(string p) { }
        public static T LoadAssetAtPath<T>(string p) where T : UnityEngine.Object { return default(T); }
        public static UnityEngine.Object LoadAssetAtPath(string p, Type t) { return null; }
    }
    public static class EditorUtility { public static void SetDirty(UnityEngine.Object o) { } }
    public class AnimationClipSettings { public bool loopTime; }
    public static class AnimationUtility
    {
        public static AnimationClipSettings GetAnimationClipSettings(AnimationClip c) { return new AnimationClipSettings(); }
        public static void SetAnimationClipSettings(AnimationClip c, AnimationClipSettings s) { }
    }
    public static class PrefabUtility { public static GameObject SaveAsPrefabAsset(GameObject go, string p) { return go; } }
    public class EditorBuildSettingsScene { public EditorBuildSettingsScene(string p, bool e) { } }
    public static class EditorBuildSettings { public static EditorBuildSettingsScene[] scenes; }
    public static class PlayerSettings
    {
        public static string companyName, productName, bundleVersion;
        public static int defaultScreenWidth, defaultScreenHeight;
        public static FullScreenMode fullScreenMode;
        public static bool resizableWindow, runInBackground;
    }
    public enum BuildTarget { StandaloneWindows64 }
    public enum BuildOptions { None }
    public struct BuildPlayerOptions { public string[] scenes; public string locationPathName; public BuildTarget target; public BuildOptions options; }
    public static class BuildPipeline { public static Build.Reporting.BuildReport BuildPlayer(BuildPlayerOptions o) { return new Build.Reporting.BuildReport(); } }

    namespace Animations
    {
        public enum AnimatorConditionMode { Equals }
        public class AnimatorStateTransition { public bool canTransitionToSelf, hasExitTime; public float duration; public void AddCondition(AnimatorConditionMode m, float t, string p) { } }
        public class AnimatorState { public Motion motion; public bool speedParameterActive; public string speedParameter; }
        public class AnimatorStateMachine
        {
            public AnimatorState defaultState;
            public AnimatorState AddState(string n) { return new AnimatorState(); }
            public AnimatorStateTransition AddAnyStateTransition(AnimatorState s) { return new AnimatorStateTransition(); }
        }
        public class AnimatorControllerLayer { public AnimatorStateMachine stateMachine = new AnimatorStateMachine(); }
        public class AnimatorController : RuntimeAnimatorController
        {
            public AnimatorControllerLayer[] layers = { new AnimatorControllerLayer() };
            public static AnimatorController CreateAnimatorControllerAtPath(string p) { return new AnimatorController(); }
            public void AddParameter(string n, AnimatorControllerParameterType t) { }
        }
    }
    namespace SceneManagement
    {
        public enum NewSceneSetup { EmptyScene, DefaultGameObjects }
        public enum NewSceneMode { Single }
        public enum OpenSceneMode { Single }
        public static class EditorSceneManager
        {
            public static UnityEngine.SceneManagement.Scene NewScene(NewSceneSetup s, NewSceneMode m) { return default(UnityEngine.SceneManagement.Scene); }
            public static UnityEngine.SceneManagement.Scene OpenScene(string p, OpenSceneMode m) { return default(UnityEngine.SceneManagement.Scene); }
            public static bool SaveScene(UnityEngine.SceneManagement.Scene s, string p) { return true; }
        }
    }
    namespace Build.Reporting
    {
        public enum BuildResult { Succeeded, Failed }
        public struct BuildSummary { public BuildResult result; public ulong totalSize; public TimeSpan totalTime; public int totalErrors; }
        public class BuildReport { public BuildSummary summary; }
    }
}

namespace NUnit.Framework
{
    public class TestAttribute : Attribute { }
    public static class Assert
    {
        public static void AreEqual(object a, object b) { }
        public static void AreEqual(double a, double b, double d) { }
        public static void Greater(double a, double b) { }
        public static void GreaterOrEqual(double a, double b, string m = "") { }
        public static void Less(double a, double b, string m = "") { }
        public static void IsTrue(bool b) { }
        public static void IsNotNull(object o) { }
    }
}
