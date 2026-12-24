// Stand-ins for what Game/Visual touches: meshes, materials, particles, lines, light, post-processing. Test-only.
// Types that Unity.cs already has are extended here as partials.
using System; using System.Collections.Generic; using System.Linq;
namespace UnityEngine {
 public enum RuntimeInitializeLoadType{ AfterSceneLoad, BeforeSceneLoad, AfterAssembliesLoaded, BeforeSplashScreen, SubsystemRegistration }
 [AttributeUsage(AttributeTargets.Method)] public class RuntimeInitializeOnLoadMethodAttribute:Attribute{ public RuntimeInitializeOnLoadMethodAttribute(){} public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t){} }
 public static class PlayerPrefs{ public static Dictionary<string,int> Ints=new(); public static int GetInt(string k,int d=0)=>Ints.TryGetValue(k,out var v)?v:d; public static void SetInt(string k,int v)=>Ints[k]=v; public static void Save(){} }

 public struct Vector4{ public float x,y,z,w; public Vector4(float a,float b,float c,float d){x=a;y=b;z=c;w=d;} }
 public struct Color32{ public byte r,g,b,a; public static implicit operator Color32(Color c)=>new(){r=B(c.r),g=B(c.g),b=B(c.b),a=B(c.a)}; static byte B(float f)=>(byte)Math.Round(Math.Clamp(f,0,1)*255); }
 public partial struct Color{ public Color linear=>new(Mathf.Pow(r,2.2f),Mathf.Pow(g,2.2f),Mathf.Pow(b,2.2f),a); public static Color Lerp(Color a,Color b,float t){ t=Mathf.Clamp01(t); return new(a.r+(b.r-a.r)*t,a.g+(b.g-a.g)*t,a.b+(b.b-a.b)*t,a.a+(b.a-a.a)*t);} public static Color operator*(Color c,float f)=>new(c.r*f,c.g*f,c.b*f,c.a*f);
  public static Color HSVToRGB(float h,float s,float v){ float F(float n){ float k=(n+h*6)%6; return v-v*s*Math.Max(0,Math.Min(Math.Min(k,4-k),1)); } return new(F(5),F(3),F(1)); } }
 public static partial class Mathf{ public const float PI=(float)Math.PI; public static float Sqrt(float a)=>(float)Math.Sqrt(a); public static float Sin(float a)=>(float)Math.Sin(a); public static float Cos(float a)=>(float)Math.Cos(a); public static int Clamp(int a,int b,int c)=>Math.Clamp(a,b,c);
  public static float Lerp(float a,float b,float t)=>a+(b-a)*Clamp01(t); public static float LerpAngle(float a,float b,float t){ float d=((b-a)%360+540)%360-180; return a+d*Clamp01(t);} public static float SmoothStep(float a,float b,float t){ t=Clamp01(t); return a+(b-a)*t*t*(3-2*t);} public static float MoveTowards(float a,float b,float d)=>Math.Abs(b-a)<=d?b:a+Math.Sign(b-a)*d; }
 public static partial class Time{ public static float unscaledTime; }
 public static partial class Application{ public static bool isMobilePlatform; }

 public class Shader:Object{ }
 public partial class Material{ public Shader shader; public Dictionary<string,object> Set=new(); public Material(){} public Material(Shader s){shader=s; if(s!=null) name=s.name;} public Material(Material m){shader=m.shader;name=m.name;Set=new(m.Set);} public void SetFloat(string n,float v)=>Set[n]=v; public void SetColor(string n,Color v)=>Set[n]=v; public void SetVector(string n,Vector4 v)=>Set[n]=v; }
 public partial class Mesh:Object{ public Vector3[] vertices; public Vector2[] uv; public Color[] colors; public int[] triangles; public void RecalculateBounds(){} public void RecalculateNormals(){} }
 public struct Bounds{ public Vector3 min,max; }
 public partial class Renderer{ public bool enabled=true,receiveShadows; public int sortingOrder; public Bounds bounds; public UnityEngine.Rendering.ShadowCastingMode shadowCastingMode; public Material[] worn={new Material()}; public Material sharedMaterial{ get=>worn.Length>0?worn[0]:null; set=>worn=new[]{value}; } public Material[] sharedMaterials{ get=>(Material[])worn.Clone(); set=>worn=value; } }
 public class MeshFilter:Component{ public Mesh sharedMesh; }
 public class MeshRenderer:Renderer{ public uint User; public void SetShaderUserValue(uint v)=>User=v; } public class SkinnedMeshRenderer:Renderer{ public uint User; public void SetShaderUserValue(uint v)=>User=v; }

 public partial class Component{ public T GetComponentInParent<T>(){ for(var t=transform;t is not null;t=t.parent){ var c=t.gameObject.GetComponent<T>(); if(c!=null) return c; } return default; } public T[] GetComponentsInChildren<T>(bool all=false)=>gameObject.GetComponentsInChildren<T>(all); }
 public partial class GameObject{ partial void Added(Component c){ if(c is ParticleSystem) AddComponent(typeof(ParticleSystemRenderer)); } public T GetComponentInParent<T>()=>transform.GetComponentInParent<T>(); public T[] GetComponentsInChildren<T>(bool all=false)=>comps.OfType<T>().Concat(tf.kids.SelectMany(k=>k.gameObject.GetComponentsInChildren<T>(all))).ToArray(); }
 public static partial class World{ public static void LateFrame(){ foreach(var m in Active()) if(!m.dead&&m.enabled) Call(m,"LateUpdate"); Time.unscaledTime+=Time.unscaledDeltaTime; ParticleSystem.Advance(Time.deltaTime,Time.unscaledDeltaTime); } }

 public enum CameraClearFlags{ Skybox=1, SolidColor=2 } public partial class Camera{ public float nearClipPlane=0.3f; public CameraClearFlags clearFlags; public bool allowMSAA=true; public Color backgroundColor; }
 public enum LightType{ Spot, Directional, Point } public enum LightShadows{ None, Hard, Soft } public class Light:Behaviour{ public LightType type=LightType.Point; public Color color; public float intensity,shadowStrength; public LightShadows shadows; }
 public enum FogMode{ Linear=1, Exponential, ExponentialSquared } public class RenderSettings:Object{ public static bool fog; public static float fogDensity; public static FogMode fogMode; public static Color fogColor,ambientSkyColor,ambientEquatorColor,ambientGroundColor; public static UnityEngine.Rendering.AmbientMode ambientMode; public static Material skybox; public static Light sun; }

 public struct Keyframe{ public float time,value,inTangent,outTangent; public Keyframe(float t,float v){time=t;value=v;inTangent=outTangent=0;} public Keyframe(float t,float v,float i,float o){time=t;value=v;inTangent=i;outTangent=o;} } public class AnimationCurve{ public Keyframe[] keys; public AnimationCurve(params Keyframe[] k)=>keys=k; }
 public struct GradientColorKey{ public GradientColorKey(Color c,float t){} } public struct GradientAlphaKey{ public GradientAlphaKey(float a,float t){} } public class Gradient{ public void SetKeys(GradientColorKey[] c,GradientAlphaKey[] a){} }

 public enum LineTextureMode{ Stretch, Tile } public enum LineAlignment{ View, TransformZ }
 public class LineRenderer:Renderer{ public bool applyActiveColorSpace; public Vector3[] At={}; public int positionCount{ get=>At.Length; set=>Array.Resize(ref At,value); } public void SetPosition(int i,Vector3 v)=>At[i]=v; public bool useWorldSpace; public float widthMultiplier; public Color startColor,endColor; public int numCornerVertices,numCapVertices; public Vector2 textureScale; public LineTextureMode textureMode; public LineAlignment alignment; }
 public class TrailRenderer:Renderer{ public bool applyActiveColorSpace; public int Cleared; public bool emitting=true; public float time,minVertexDistance,startWidth,endWidth; public Color startColor,endColor; public void Clear()=>Cleared++; }

 public enum ParticleSystemSimulationSpace{ Local, World } public enum ParticleSystemCullingMode{ Automatic, PauseAndCatchup, Pause, AlwaysSimulate } public enum ParticleSystemRenderMode{ Billboard, Stretch, HorizontalBillboard, VerticalBillboard, Mesh } public enum ParticleSystemVertexStream{ Position, Normal, Tangent, Color, UV }
 public class ParticleSystemRenderer:Renderer{ public ParticleSystemRenderMode renderMode; public float lengthScale,velocityScale,minParticleSize,maxParticleSize; public bool enableGPUInstancing,applyActiveColorSpace=true; public Mesh mesh; public void SetActiveVertexStreams(List<ParticleSystemVertexStream> s){} }
 public class ParticleSystem:Component{
  static readonly List<ParticleSystem> made=new(); readonly List<float> lives=new(); internal float speed=1; internal bool unscaled; internal int most=1000; public List<EmitParams> Log=new();
  public ParticleSystem()=>made.Add(this);
  /// Runs every system's clock and lets its particles die.
  public static void Advance(float dt,float real){ made.RemoveAll(p=>p.dead); foreach(var p in made){ float t=(p.unscaled?real:dt)*p.speed; for(int i=0;i<p.lives.Count;i++) p.lives[i]-=t; p.lives.RemoveAll(l=>l<=0); } }
  public int particleCount=>lives.Count; public void Clear()=>lives.Clear(); public void Emit(EmitParams e,int n){ for(int i=0;i<n&&lives.Count<most;i++){ lives.Add(e.startLifetime); Log.Add(e); } }
  public struct EmitParams{ public Vector3 position,velocity,rotation3D; public float startLifetime,startSize,rotation; public Color32 startColor; }
  public struct MinMaxCurve{ public MinMaxCurve(float a,float b){} public MinMaxCurve(float m,AnimationCurve c){} public static implicit operator MinMaxCurve(float f)=>default; } public struct MinMaxGradient{ public MinMaxGradient(Gradient g){} }
  public struct MainModule{ internal ParticleSystem p; public bool playOnAwake{set{}} public bool loop{set{}} public bool startRotation3D{set{}} public ParticleSystemSimulationSpace simulationSpace{set{}} public int maxParticles{get=>p.most;set=>p.most=value;} public bool useUnscaledTime{set=>p.unscaled=value;} public ParticleSystemCullingMode cullingMode{set{}} public MinMaxCurve startSpeed{set{}} public MinMaxCurve gravityModifier{set{}} public float simulationSpeed{get=>p.speed;set=>p.speed=value;} }
  public struct EmissionModule{ public bool enabled{set{}} } public struct ShapeModule{ public bool enabled{set{}} } public struct SizeOverLifetimeModule{ public bool enabled{set{}} public MinMaxCurve size{set{}} } public struct ColorOverLifetimeModule{ public bool enabled{set{}} public MinMaxGradient color{set{}} }
  public struct LimitVelocityOverLifetimeModule{ public bool enabled{set{}} public MinMaxCurve limit{set{}} public MinMaxCurve drag{set{}} public bool multiplyDragByParticleSize{set{}} public bool multiplyDragByParticleVelocity{set{}} } public struct RotationOverLifetimeModule{ public bool enabled{set{}} public MinMaxCurve z{set{}} }
  public MainModule main=>new(){p=this}; public EmissionModule emission=>default; public ShapeModule shape=>default; public SizeOverLifetimeModule sizeOverLifetime=>default; public ColorOverLifetimeModule colorOverLifetime=>default; public LimitVelocityOverLifetimeModule limitVelocityOverLifetime=>default; public RotationOverLifetimeModule rotationOverLifetime=>default; }
}
namespace UnityEngine.Rendering {
 public enum ShadowCastingMode{ Off, On } public enum AmbientMode{ Skybox, Trilight, Flat=3 } public struct ScriptableRenderContext{} public class RenderPipelineAsset:ScriptableObject{} public static partial class GraphicsSettings{ public static RenderPipelineAsset currentRenderPipeline; }
 public static class RenderPipelineManager{ public static event Action<ScriptableRenderContext,Camera> beginCameraRendering,endCameraRendering; public static void Draw(Camera c,Action picture){ beginCameraRendering?.Invoke(default,c); picture(); endCameraRendering?.Invoke(default,c); } }
 public class VolumeParameter<T>{ public T value; public bool overrideState; public void Override(T v){value=v;overrideState=true;} } public class VolumeComponent:ScriptableObject{}
 public class VolumeProfile:ScriptableObject{ public List<VolumeComponent> components=new(); public T Add<T>(bool overrides=false) where T:VolumeComponent,new(){ var c=new T(); components.Add(c); return c; } } public class Volume:MonoBehaviour{ public bool isGlobal; public float priority; public VolumeProfile sharedProfile; }
}
namespace UnityEngine.Rendering.Universal {
 public enum TonemappingMode{ None, Neutral, ACES } public class Tonemapping:VolumeComponent{ public VolumeParameter<TonemappingMode> mode=new(); } public class Bloom:VolumeComponent{ public VolumeParameter<float> threshold=new(),intensity=new(),scatter=new(); public VolumeParameter<int> maxIterations=new(); }
 public class Vignette:VolumeComponent{ public VolumeParameter<float> intensity=new(),smoothness=new(); } public class ColorAdjustments:VolumeComponent{ public VolumeParameter<float> saturation=new(),contrast=new(); public VolumeParameter<Color> colorFilter=new(); }
 public class UniversalAdditionalCameraData:MonoBehaviour{ public bool renderPostProcessing; } public static class CameraExtensions{ public static UniversalAdditionalCameraData GetUniversalAdditionalCameraData(this Camera c)=>c.GetComponent<UniversalAdditionalCameraData>()??c.gameObject.AddComponent<UniversalAdditionalCameraData>(); }
 public class UniversalRenderPipelineAsset:RenderPipelineAsset{ public float renderScale=1,shadowDistance=70; }
}
