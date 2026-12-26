// Minimal Unity 2022.3 LTS API stubs solely for offline C# 9.0 Roslyn syntax/type verification.
// Excluded from Unity builds because this directory ends with '~' (Tests~).
using System;
using System.Collections;
using System.Collections.Generic;

namespace UnityEngine
{
    public class Object
    {
        public string name { get; set; }
        public virtual int GetInstanceID() => 0;
        public static void Destroy(Object obj) { }
        public static void DestroyImmediate(Object obj) { }
        public static T Instantiate<T>(T original, Transform parent = null) where T : Object => original;
        public static T FindObjectOfType<T>() where T : Object => null;
        public static bool operator ==(Object a, Object b) => ReferenceEquals(a, b);
        public static bool operator !=(Object a, Object b) => !ReferenceEquals(a, b);
        public override bool Equals(object obj) => ReferenceEquals(this, obj);
        public override int GetHashCode() => 0;
    }

    public class ScriptableObject : Object
    {
        public static T CreateInstance<T>() where T : ScriptableObject => Activator.CreateInstance<T>();
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public sealed class SerializeField : Attribute { }
    [AttributeUsage(AttributeTargets.All)] public sealed class HeaderAttribute : Attribute { public HeaderAttribute(string header) { } }
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)] public sealed class RequireComponent : Attribute { public RequireComponent(Type requiredComponent) { } }

    public enum Space { World, Self }
    public enum QueryTriggerInteraction { UseGlobal, Ignore, Collide }
    public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad }
    public enum ScreenOrientation { LandscapeLeft, LandscapeRight, Portrait }
    public static class SleepTimeout { public const int NeverSleep = -1; public const int SystemSetting = -2; }
    public enum LightType { Spot, Directional, Point, Area }
    public enum LightShadows { None, Hard, Soft }
    public enum CameraClearFlags { Skybox, SolidColor, Depth, Nothing }
    public enum RenderMode { ScreenSpaceOverlay, ScreenSpaceCamera, WorldSpace }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum FogMode { Linear = 1, Exponential, ExponentialSquared }
    public enum KeyCode { R, Q, E, Escape }
    public enum HumanBodyBones { RightHand, Chest, Head }

    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new Vector2(0, 0);
        public static Vector2 one => new Vector2(1, 1);
        public float magnitude => MathF.Sqrt(x * x + y * y);
        public float sqrMagnitude => x * x + y * y;
        public Vector2 normalized => magnitude > 1e-5f ? new Vector2(x / magnitude, y / magnitude) : zero;
        public void Normalize() { var n = normalized; x = n.x; y = n.y; }
        public static Vector2 ClampMagnitude(Vector2 v, float maxLength) => v.magnitude > maxLength ? v.normalized * maxLength : v;
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator *(Vector2 a, float d) => new Vector2(a.x * d, a.y * d);
        public static Vector2 operator /(Vector2 a, float d) => new Vector2(a.x / d, a.y / d);
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => new Vector3(0, 0, 0);
        public static Vector3 one => new Vector3(1, 1, 1);
        public static Vector3 up => new Vector3(0, 1, 0);
        public static Vector3 forward => new Vector3(0, 0, 1);
        public float magnitude => MathF.Sqrt(x * x + y * y + z * z);
        public float sqrMagnitude => x * x + y * y + z * z;
        public Vector3 normalized => magnitude > 1e-5f ? this / magnitude : zero;
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Math.Clamp(t, 0, 1);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float d) => new Vector3(a.x * d, a.y * d, a.z * d);
        public static Vector3 operator /(Vector3 a, float d) => new Vector3(a.x / d, a.y / d, a.z / d);
    }

    public struct Quaternion
    {
        public static Quaternion identity => default;
        public static Quaternion Euler(float x, float y, float z) => default;
        public static Quaternion LookRotation(Vector3 forward, Vector3 up = default) => default;
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) => default;
        public static Vector3 operator *(Quaternion q, Vector3 v) => v;
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1, 1, 1, 1);
        public static Color operator *(Color c, float d) => new Color(c.r * d, c.g * d, c.b * d, c.a);
    }

    public struct LayerMask { public static implicit operator LayerMask(int v) => default; public static implicit operator int(LayerMask m) => 0; }
    public struct Ray { public Vector3 GetPoint(float d) => Vector3.zero; }
    public struct RaycastHit { public Collider collider; public Transform transform; public Vector3 point; public Vector3 normal; public float distance; }

    public static class Mathf
    {
        public const float PI = MathF.PI;
        public const float Rad2Deg = 180f / MathF.PI;
        public static float Clamp(float v, float min, float max) => Math.Clamp(v, min, max);
        public static int Clamp(int v, int min, int max) => Math.Clamp(v, min, max);
        public static float Clamp01(float v) => Math.Clamp(v, 0f, 1f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float Max(float a, float b) => MathF.Max(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static float Sin(float f) => MathF.Sin(f);
        public static float Cos(float f) => MathF.Cos(f);
        public static float Atan2(float y, float x) => MathF.Atan2(y, x);
        public static float Sqrt(float f) => MathF.Sqrt(f);
        public static float Pow(float f, float p) => MathF.Pow(f, p);
        public static int CeilToInt(float f) => (int)MathF.Ceiling(f);
        public static int FloorToInt(float f) => (int)MathF.Floor(f);
        public static int RoundToInt(float f) => (int)MathF.Round(f);
    }

    public static class Random
    {
        public static float value => 0.5f;
        public static Vector2 insideUnitCircle => Vector2.zero;
        public static float Range(float min, float max) => (min + max) * 0.5f;
        public static int Range(int min, int max) => min;
    }

    public static class Time { public static float deltaTime => 0.016f; public static float unscaledDeltaTime => 0.016f; public static float time => 0f; public static float timeScale { get; set; } = 1f; }
    public static class Debug { public static void Log(object msg) { } public static void LogWarning(object msg) { } public static void LogError(object msg) { } public static void LogException(Exception ex) { } }
    public static class Application { public static string persistentDataPath => "."; public static int targetFrameRate { get; set; } public static bool isBatchMode => false; public static void Quit() { } }
    public static class Screen { public static int sleepTimeout { get; set; } public static ScreenOrientation orientation { get; set; } }
    public static class Input { public static float GetAxisRaw(string n) => 0f; public static float GetAxis(string n) => 0f; public static bool GetButtonDown(string n) => false; public static bool GetKeyDown(KeyCode k) => false; public static bool GetMouseButton(int b) => false; }
    public sealed class AudioListener : Behaviour { public static float volume { get; set; } }
    public static class JsonUtility { public static string ToJson(object obj, bool pretty = false) => "{}"; public static T FromJson<T>(string json) => default; }
    public static class Physics { public static bool Raycast(Vector3 o, Vector3 d, out RaycastHit h, float dist, int mask, QueryTriggerInteraction q = QueryTriggerInteraction.UseGlobal) { h = default; return false; } public static bool Raycast(Ray r, out RaycastHit h, float dist, int mask, QueryTriggerInteraction q = QueryTriggerInteraction.UseGlobal) { h = default; return false; } public static bool SphereCast(Vector3 o, float rad, Vector3 d, out RaycastHit h, float dist, int mask, QueryTriggerInteraction q = QueryTriggerInteraction.UseGlobal) { h = default; return false; } }
    public static class Resources { public static T Load<T>(string path) where T : Object => null; public static T GetBuiltinResource<T>(string path) where T : Object => null; }
    public sealed class Shader : Object { public static int PropertyToID(string n) => 0; public static Shader Find(string n) => null; }
    public static class QualitySettings { public static string[] names => new[] { "Low", "Balanced", "High" }; public static float lodBias { get; set; } public static int vSyncCount { get; set; } public static Rendering.RenderPipelineAsset renderPipeline { get; set; } public static void SetQualityLevel(int index, bool applyExpensiveChanges = true) { } }
    public static class RenderSettings { public static Rendering.AmbientMode ambientMode { get; set; } public static Color ambientSkyColor { get; set; } public static Color ambientEquatorColor { get; set; } public static Color ambientGroundColor { get; set; } public static bool fog { get; set; } public static FogMode fogMode { get; set; } public static float fogStartDistance { get; set; } public static float fogEndDistance { get; set; } public static Color fogColor { get; set; } }

    public class Component : Object
    {
        public Transform transform { get; } = new Transform();
        public GameObject gameObject { get; } = new GameObject();
        public T GetComponent<T>() where T : Component => null;
        public T[] GetComponents<T>() => Array.Empty<T>();
        public T GetComponentInChildren<T>(bool includeInactive = false) where T : Component => null;
        public T[] GetComponentsInChildren<T>(bool includeInactive = false) => Array.Empty<T>();
        public T GetComponentInParent<T>() where T : Component => null;
    }

    public class Behaviour : Component { public bool enabled { get; set; } = true; }
    public class MonoBehaviour : Behaviour { }

    public class GameObject : Object
    {
        public GameObject(string name = "") { this.name = name; }
        public GameObject(string name, params Type[] components) { this.name = name; }
        public string tag { get; set; }
        public bool activeSelf => true;
        public bool activeInHierarchy => true;
        public Transform transform { get; } = new Transform();
        public void SetActive(bool v) { }
        public T AddComponent<T>() where T : Component => default;
        public T GetComponent<T>() where T : Component => null;
        public T GetComponentInChildren<T>(bool includeInactive = false) where T : Component => null;
        public T[] GetComponents<T>() => Array.Empty<T>();
        public static GameObject FindWithTag(string tag) => null;
        public static GameObject CreatePrimitive(PrimitiveType type) => new GameObject();
    }

    public class Transform : Component
    {
        public Vector3 position { get; set; }
        public Vector3 localPosition { get; set; }
        public Vector3 localScale { get; set; } = Vector3.one;
        public Vector3 forward => Vector3.forward;
        public Vector3 eulerAngles { get; set; }
        public Quaternion rotation { get; set; }
        public Quaternion localRotation { get; set; }
        public void SetParent(Transform p, bool worldPositionStays = true) { }
        public void SetPositionAndRotation(Vector3 p, Quaternion r) { }
        public void Rotate(float x, float y, float z, Space s = Space.Self) { }
        public Transform Find(string n) => null;
        public bool IsChildOf(Transform parent) => false;
    }

    public class RectTransform : Transform
    {
        public Vector2 anchorMin { get; set; }
        public Vector2 anchorMax { get; set; }
        public Vector2 anchoredPosition { get; set; }
        public Vector2 sizeDelta { get; set; }
        public Vector2 offsetMin { get; set; }
        public Vector2 offsetMax { get; set; }
    }

    public static class RectTransformUtility
    {
        public static bool ScreenPointToLocalPointInRectangle(RectTransform rect, Vector2 screenPoint, Camera cam, out Vector2 localPoint) { localPoint = Vector2.zero; return true; }
    }

    public class CharacterController : Collider { public bool isGrounded => true; public float stepOffset { get; set; } public Vector3 center { get; set; } public float radius { get; set; } public float height { get; set; } public void Move(Vector3 motion) { } }
    public class Collider : Component { public bool enabled { get; set; } = true; }
    public class CapsuleCollider : Collider { public Vector3 center { get; set; } public float radius { get; set; } public float height { get; set; } }
    public class MeshCollider : Collider { public Mesh sharedMesh { get; set; } }
    public class Mesh : Object { }
    public class MeshFilter : Component { public Mesh sharedMesh { get; set; } }
    public class Renderer : Component { public Material sharedMaterial { get; set; } public void GetPropertyBlock(MaterialPropertyBlock b) { } public void SetPropertyBlock(MaterialPropertyBlock b) { } }
    public class MeshRenderer : Renderer { }
    public class LineRenderer : Renderer { public bool loop { get; set; } public bool useWorldSpace { get; set; } public int positionCount { get; set; } public float startWidth { get; set; } public float endWidth { get; set; } public void SetPosition(int idx, Vector3 pos) { } }
    public class MaterialPropertyBlock { public void SetColor(int id, Color c) { } public void SetColor(string n, Color c) { } }
    public class Material : Object { public Material(Shader s) { } public Shader shader { get; set; } public int renderQueue { get; set; } public bool HasProperty(string n) => true; public void SetColor(string n, Color c) { } public void SetFloat(string n, float v) { } public void SetInt(string n, int v) { } public void EnableKeyword(string k) { } }
    public class Camera : Behaviour { public static Camera main => null; public CameraClearFlags clearFlags { get; set; } public Color backgroundColor { get; set; } public float nearClipPlane { get; set; } public float farClipPlane { get; set; } public float fieldOfView { get; set; } public Ray ViewportPointToRay(Vector3 p) => default; }
    public class Light : Behaviour { public LightType type { get; set; } public Color color { get; set; } public float intensity { get; set; } public LightShadows shadows { get; set; } }
    public class AudioClip : Object { public static AudioClip Create(string n, int len, int ch, int freq, bool stream) => new AudioClip(); public void SetData(float[] data, int offset) { } }
    public class AudioSource : Behaviour { public bool playOnAwake { get; set; } public float spatialBlend { get; set; } public float pitch { get; set; } public void PlayOneShot(AudioClip c, float v = 1f) { } }
    public class Font : Object { }
    public class RuntimeAnimatorController : Object { }
    public class Animator : Behaviour { public RuntimeAnimatorController runtimeAnimatorController { get; set; } public bool isHuman => false; public Transform GetBoneTransform(HumanBodyBones b) => null; public void SetFloat(int id, float v, float damp, float dt) { } public void SetBool(int id, bool v) { } public static int StringToHash(string n) => 0; }
    public class Canvas : Behaviour { public RenderMode renderMode { get; set; } public Camera worldCamera { get; set; } }
    public struct LOD { public LOD(float h, Renderer[] r) { } }
    public class LODGroup : Component { public void SetLODs(LOD[] lods) { } public void RecalculateBounds() { } }
}

namespace UnityEngine.AI
{
    public struct NavMeshHit { public Vector3 position; }
    public static class NavMesh { public const int AllAreas = -1; public static bool SamplePosition(Vector3 s, out NavMeshHit hit, float d, int mask) { hit = default; return true; } }
    public class NavMeshAgent : Behaviour { public float speed { get; set; } public float radius { get; set; } public float height { get; set; } public float angularSpeed { get; set; } public float acceleration { get; set; } public float stoppingDistance { get; set; } public bool isOnNavMesh => true; public bool hasPath => false; public float remainingDistance => 0f; public void ResetPath() { } public void SetDestination(Vector3 p) { } }
}

namespace UnityEngine.Rendering
{
    public enum AmbientMode { Skybox, Trilight, Flat }
    public enum BlendMode { Zero, One, DstColor, SrcColor, OneMinusDstColor, SrcAlpha, OneMinusSrcColor, DstAlpha, OneMinusDstAlpha, SrcAlphaSaturate, OneMinusSrcAlpha }
    public enum RenderQueue { Background = 1000, Geometry = 2000, AlphaTest = 2450, Transparent = 3000 }
    public class RenderPipelineAsset : ScriptableObject { }
    public static class GraphicsSettings { public static RenderPipelineAsset renderPipelineAsset { get; set; } public static RenderPipelineAsset currentRenderPipeline { get; set; } }
}

namespace UnityEngine.Rendering.Universal
{
    public class ScriptableRendererData : ScriptableObject { }
    public class UniversalRendererData : ScriptableRendererData { }
    public class UniversalRenderPipelineAsset : UnityEngine.Rendering.RenderPipelineAsset
    {
        public float renderScale { get; set; }
        public float shadowDistance { get; set; }
        public int msaaSampleCount { get; set; }
        public bool supportsHDR { get; set; }
        public int shadowCascadeCount { get; set; }
        public static UniversalRenderPipelineAsset Create(ScriptableRendererData data) => new UniversalRenderPipelineAsset();
    }
}

namespace UnityEngine.SceneManagement
{
    public struct Scene { public string name { get; set; } }
    public static class SceneManager { public static void LoadScene(string n) { } public static Scene GetActiveScene() => default; }
}

namespace UnityEngine.EventSystems
{
    public class PointerEventData { public int pointerId; public Vector2 position; }
    public interface IPointerDownHandler { void OnPointerDown(PointerEventData e); }
    public interface IPointerUpHandler { void OnPointerUp(PointerEventData e); }
    public interface IPointerExitHandler { void OnPointerExit(PointerEventData e); }
    public interface IDragHandler { void OnDrag(PointerEventData e); }
    public class EventSystem : MonoBehaviour { }
    public class StandaloneInputModule : MonoBehaviour { }
}

namespace UnityEngine.UI
{
    public class Graphic : MonoBehaviour { public Color color { get; set; } public bool raycastTarget { get; set; } public RectTransform rectTransform { get; } = new RectTransform(); }
    public class Image : Graphic { }
    public class Text : Graphic { public string text { get; set; } public Font font { get; set; } public int fontSize { get; set; } public TextAnchor alignment { get; set; } }
    public class ButtonClickedEvent { public void AddListener(Action a) { } }
    public class Button : MonoBehaviour { public Graphic targetGraphic { get; set; } public ButtonClickedEvent onClick { get; } = new ButtonClickedEvent(); }
    public class SliderEvent { public void AddListener(Action<float> a) { } }
    public class Slider : MonoBehaviour { public enum Direction { LeftToRight } public float minValue { get; set; } public float maxValue { get; set; } public float value { get; set; } public RectTransform fillRect { get; set; } public Direction direction { get; set; } public SliderEvent onValueChanged { get; } = new SliderEvent(); public void SetValueWithoutNotify(float v) { value = v; } }
    public class CanvasScaler : MonoBehaviour { public enum ScaleMode { ConstantPixelSize, ScaleWithScreenSize } public ScaleMode uiScaleMode { get; set; } public Vector2 referenceResolution { get; set; } public float matchWidthOrHeight { get; set; } }
    public class GraphicRaycaster : MonoBehaviour { }
}

namespace UnityEditor
{
    using UnityEngine;
    [AttributeUsage(AttributeTargets.Method)] public sealed class MenuItem : Attribute { public MenuItem(string itemName) { } }
    public enum BuildTargetGroup { Android = 13 }
    public enum BuildTarget { Android = 13 }
    public enum BuildOptions { None = 0 }
    public enum AndroidSdkVersions { AndroidApiLevel29 = 29, AndroidApiLevel34 = 34 }
    public enum AndroidArchitecture { ARM64 = 2 }
    public enum ScriptingImplementation { IL2CPP = 1 }
    public enum ManagedStrippingLevel { Medium = 2 }
    public enum UIOrientation { LandscapeLeft = 3 }
    public enum AndroidBuildSystem { Gradle = 1 }
    [Flags] public enum StaticEditorFlags { BatchingStatic = 4, NavigationStatic = 8 }
    public struct BuildPlayerOptions { public string[] scenes; public string locationPathName; public BuildTarget target; public BuildTargetGroup targetGroup; public BuildOptions options; }
    public class EditorBuildSettingsScene { public EditorBuildSettingsScene(string path, bool enabled) { } }
    public static class EditorBuildSettings { public static EditorBuildSettingsScene[] scenes { get; set; } }
    public static class EditorApplication { public static void Exit(int code) { } }
    public static class EditorUtility { public static void SetDirty(Object target) { } }
    public static class GameObjectUtility { public static void SetStaticEditorFlags(GameObject go, StaticEditorFlags flags) { } }
    public static class PrefabUtility { public static GameObject SaveAsPrefabAsset(GameObject obj, string path) => obj; public static Object InstantiatePrefab(Object asset, Transform parent = null) => new GameObject(); }
    public static class AssetDatabase { public static void Refresh() { } public static void SaveAssets() { } public static T LoadAssetAtPath<T>(string path) where T : Object => null; public static Object[] LoadAllAssetsAtPath(string path) => Array.Empty<Object>(); public static void CreateAsset(Object asset, string path) { } }
    public static class EditorUserBuildSettings { public static bool buildAppBundle { get; set; } public static AndroidBuildSystem androidBuildSystem { get; set; } public static void SwitchActiveBuildTarget(BuildTargetGroup g, BuildTarget t) { } }
    public static class PlayerSettings
    {
        public static string companyName { get; set; }
        public static string productName { get; set; }
        public static string bundleVersion { get; set; }
        public static UIOrientation defaultInterfaceOrientation { get; set; }
        public static bool allowedAutorotateToPortrait { get; set; }
        public static bool allowedAutorotateToPortraitUpsideDown { get; set; }
        public static bool allowedAutorotateToLandscapeLeft { get; set; }
        public static bool allowedAutorotateToLandscapeRight { get; set; }
        public static bool stripEngineCode { get; set; }
        public static void SetApplicationIdentifier(BuildTargetGroup g, string id) { }
        public static void SetScriptingBackend(BuildTargetGroup g, ScriptingImplementation s) { }
        public static void SetManagedStrippingLevel(BuildTargetGroup g, ManagedStrippingLevel l) { }
        public static class Android
        {
            public static int bundleVersionCode { get; set; }
            public static AndroidArchitecture targetArchitectures { get; set; }
            public static AndroidSdkVersions minSdkVersion { get; set; }
            public static AndroidSdkVersions targetSdkVersion { get; set; }
        }
    }
}

namespace UnityEditor.AI { public static class NavMeshBuilder { public static void BuildNavMesh() { } } }
namespace UnityEditor.Build.Reporting { public enum BuildResult { Succeeded = 1, Failed = 2 } public struct BuildSummary { public BuildResult result; public int totalErrors; } public class BuildReport { public BuildSummary summary; } }
namespace UnityEditor { using UnityEditor.Build.Reporting; public static class BuildPipeline { public static BuildReport BuildPlayer(BuildPlayerOptions o) => new BuildReport(); } }
namespace UnityEditor.SceneManagement { using UnityEngine.SceneManagement; public enum NewSceneSetup { EmptyScene } public enum NewSceneMode { Single } public static class EditorSceneManager { public static Scene NewScene(NewSceneSetup s, NewSceneMode m) => default; public static bool SaveScene(Scene s, string path) => true; } }
