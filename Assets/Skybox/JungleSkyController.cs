using UnityEngine;
using UnityEngine.Rendering;

// Drives the JungleCafe/PixelSky skybox from FiveMinuteClock.
// The clock shows one sprite per phase; this reads which sprite is showing, works out how far
// through that phase we are, and blends the sky between the phase before and the phase after.
// Phase order matches the clock art: Sunrise, Morning, Noon, Afternoon, Sunset, Dusk, Midnight, Predawn.
[ExecuteAlways]
public class JungleSkyController : MonoBehaviour
{
    [System.Serializable]
    public class SkyPhase
    {
        public string name;
        public Color zenith, mid, low, horizon;
        public Color cloudLight, cloudShade;
        public Color treeTint;
        [Range(0f, 1f)] public float treeHaze;
        public Color sunColor;
        public Color glowColor;
        [Range(0f, 1f)] public float glowStrength;
        [Range(0f, 1f)] public float stars;
        public Color lightColor;
        public float lightIntensity;
        public Color ambient;
    }

    [Header("Links")]
    public FiveMinuteClock clock;
    public Material skyMaterial;

    [Header("Time")]
    [Tooltip("On: the sky follows the clock in Play mode. Off: it uses Preview Time.")]
    public bool followClock = true;
    [Tooltip("0 = start of Sunrise, 1 = start of Morning ... 5 = end of Sunset, 8 = end of Predawn. Used in the editor and when Follow Clock is off.")]
    [Range(0f, 8f)] public float previewTime = 2.5f;

    [Header("Sun and Moon Path")]
    [Tooltip("Compass direction (degrees) of the middle of the sun's arc. Point this where your main camera looks.")]
    public float arcYaw = 0f;
    [Tooltip("How far left and right of the middle the sun rises and sets (degrees).")]
    public float arcWidth = 50f;
    [Tooltip("Height of the sun at noon (degrees above the horizon).")]
    [Range(10f, 85f)] public float maxElevation = 55f;
    [Tooltip("Height of the sun at the Sunrise and Sunset phases, so it peeks over the trees.")]
    public float horizonLift = 8f;

    [Header("Scene Lighting (optional)")]
    [Tooltip("Also tint and rotate a directional light and set the ambient colour for each phase.")]
    public bool driveLighting = false;
    public Light sunLight;
    [Tooltip("The light never drops below this angle, so the stand stays readable at sunrise and night.")]
    public float minLightElevation = 25f;

    [Header("Phases")]
    public SkyPhase[] phases = DefaultPhases();

    /// <summary>Current sky time in phases (0 = start of Sunrise).</summary>
    public float SkyTime { get; private set; }

    int lastIndex = -1;
    float phaseStart;

    static readonly int ZenithId = Shader.PropertyToID("_ZenithColor");
    static readonly int MidId = Shader.PropertyToID("_MidColor");
    static readonly int LowId = Shader.PropertyToID("_LowColor");
    static readonly int HorizonId = Shader.PropertyToID("_HorizonColor");
    static readonly int SunColorId = Shader.PropertyToID("_SunColor");
    static readonly int SunDirId = Shader.PropertyToID("_SunDir");
    static readonly int MoonDirId = Shader.PropertyToID("_MoonDir");
    static readonly int GlowId = Shader.PropertyToID("_GlowColor");
    static readonly int StarId = Shader.PropertyToID("_StarAlpha");
    static readonly int CloudLightId = Shader.PropertyToID("_CloudLight");
    static readonly int CloudShadeId = Shader.PropertyToID("_CloudShade");
    static readonly int TreeTintId = Shader.PropertyToID("_TreeTint");
    static readonly int TreeHazeId = Shader.PropertyToID("_TreeHaze");

    void OnEnable()
    {
        lastIndex = -1;
        if (skyMaterial != null) RenderSettings.skybox = skyMaterial;
        Apply(CurrentTime());
    }

    void Update()
    {
        Apply(CurrentTime());
    }

    void OnValidate()
    {
        if (isActiveAndEnabled) Apply(previewTime);
    }

    float CurrentTime()
    {
        if (!Application.isPlaying || !followClock || clock == null || clock.clockImage == null || clock.clockSprites == null)
            return previewTime;

        int index = System.Array.IndexOf(clock.clockSprites, clock.clockImage.sprite);
        if (index < 0) return previewTime;

        if (index != lastIndex)
        {
            lastIndex = index;
            phaseStart = Time.time;
        }
        float t = Mathf.Clamp01((Time.time - phaseStart) / Mathf.Max(0.01f, clock.secondsPerImage));
        return index + t;
    }

    /// <summary>Set the sky to a time in phases. 0 = start of Sunrise, 2.5 = middle of Noon.</summary>
    public void Apply(float time)
    {
        SkyTime = time;
        if (skyMaterial == null || phases == null || phases.Length == 0) return;

        // Each phase's look is reached in the middle of that phase on the clock.
        int n = phases.Length;
        float x = Mathf.Repeat(time - 0.5f, n);
        int i0 = Mathf.Min(Mathf.FloorToInt(x), n - 1);
        int i1 = (i0 + 1) % n;
        float t = x - i0;
        SkyPhase a = phases[i0], b = phases[i1];

        Color horizon = Color.Lerp(a.horizon, b.horizon, t);
        skyMaterial.SetColor(ZenithId, Color.Lerp(a.zenith, b.zenith, t));
        skyMaterial.SetColor(MidId, Color.Lerp(a.mid, b.mid, t));
        skyMaterial.SetColor(LowId, Color.Lerp(a.low, b.low, t));
        skyMaterial.SetColor(HorizonId, horizon);
        skyMaterial.SetColor(CloudLightId, Color.Lerp(a.cloudLight, b.cloudLight, t));
        skyMaterial.SetColor(CloudShadeId, Color.Lerp(a.cloudShade, b.cloudShade, t));
        skyMaterial.SetColor(SunColorId, Color.Lerp(a.sunColor, b.sunColor, t));
        skyMaterial.SetFloat(StarId, Mathf.Lerp(a.stars, b.stars, t));

        Color glow = Color.Lerp(a.glowColor, b.glowColor, t);
        glow.a = Mathf.Lerp(a.glowStrength, b.glowStrength, t);
        skyMaterial.SetColor(GlowId, glow);

        Color tint = Color.Lerp(a.treeTint, b.treeTint, t);
        tint.a = 1f;
        skyMaterial.SetColor(TreeTintId, tint);
        horizon.a = Mathf.Lerp(a.treeHaze, b.treeHaze, t);
        skyMaterial.SetColor(TreeHazeId, horizon);

        // Sun: on the horizon at Sunrise, highest at Noon, on the horizon at Sunset, below it all night.
        // Moon: up from Dusk to Predawn, highest at Midnight. (Angles assume the 8 standard phases.)
        float x8 = x * 8f / n;
        Vector3 sunDir = BodyDirection(x8 * 45f);
        float xm = x8 < 2f ? x8 + 8f : x8;
        Vector3 moonDir = BodyDirection(90f + (xm - 6f) * 60f);
        skyMaterial.SetVector(SunDirId, sunDir);
        skyMaterial.SetVector(MoonDirId, moonDir);

        if (driveLighting)
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.Lerp(a.ambient, b.ambient, t);
            if (sunLight != null)
            {
                sunLight.color = Color.Lerp(a.lightColor, b.lightColor, t);
                sunLight.intensity = Mathf.Lerp(a.lightIntensity, b.lightIntensity, t);
                Vector3 from = sunDir.y >= moonDir.y ? sunDir : moonDir;
                float minY = Mathf.Sin(minLightElevation * Mathf.Deg2Rad);
                if (from.y < minY)
                {
                    Vector3 flat = new Vector3(from.x, 0f, from.z);
                    if (flat.sqrMagnitude < 0.0001f) flat = Vector3.forward;
                    from = flat.normalized * Mathf.Cos(minLightElevation * Mathf.Deg2Rad) + Vector3.up * minY;
                }
                sunLight.transform.rotation = Quaternion.LookRotation(-from);
            }
        }
    }

    // angle 0 = rising on the left, 90 = top of the arc, 180 = setting on the right, 180-360 = below the horizon
    Vector3 BodyDirection(float angleDeg)
    {
        float ang = angleDeg * Mathf.Deg2Rad;
        float s = Mathf.Sin(ang);
        float el = (horizonLift + s * (s >= 0f ? maxElevation - horizonLift : 60f)) * Mathf.Deg2Rad;
        float az = (arcYaw - Mathf.Cos(ang) * arcWidth) * Mathf.Deg2Rad;
        return new Vector3(Mathf.Sin(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Cos(az) * Mathf.Cos(el));
    }

    static Color C(uint rgb)
    {
        return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
    }

    // Colours sampled from the clock sprites (01_Sunrise ... 08_Predawn).
    public static SkyPhase[] DefaultPhases()
    {
        return new SkyPhase[]
        {
            new SkyPhase { name = "Sunrise", zenith = C(0xfc8556), mid = C(0xfc995d), low = C(0xfcae59), horizon = C(0xfcc057),
                cloudLight = C(0xfff0d8), cloudShade = C(0xf6b48c), treeTint = new Color(0.7f, 0.76f, 0.8f), treeHaze = 0.12f,
                sunColor = C(0xffe9a0), glowColor = C(0xffe08a), glowStrength = 0.55f, stars = 0.0f,
                lightColor = C(0xffd2a0), lightIntensity = 0.9f, ambient = C(0xb08a78) },
            new SkyPhase { name = "Morning", zenith = C(0x4cbcfd), mid = C(0x6dcefc), low = C(0x8ddefc), horizon = C(0xa7eafc),
                cloudLight = C(0xffffff), cloudShade = C(0xcfeefc), treeTint = new Color(1.0f, 1.0f, 1.0f), treeHaze = 0.05f,
                sunColor = C(0xfff6c8), glowColor = C(0xffffff), glowStrength = 0.18f, stars = 0.0f,
                lightColor = C(0xfff4e0), lightIntensity = 1.1f, ambient = C(0x9fb4c4) },
            new SkyPhase { name = "Noon", zenith = C(0x2cc9fd), mid = C(0x5cd9fc), low = C(0x82e6fc), horizon = C(0xa0f2fb),
                cloudLight = C(0xffffff), cloudShade = C(0xd2f3fd), treeTint = new Color(0.92f, 0.95f, 0.92f), treeHaze = 0.04f,
                sunColor = C(0xffffff), glowColor = C(0xffffff), glowStrength = 0.15f, stars = 0.0f,
                lightColor = C(0xffffff), lightIntensity = 1.2f, ambient = C(0xa8bcc8) },
            new SkyPhase { name = "Afternoon", zenith = C(0x359cfc), mid = C(0x4faffc), low = C(0x76c6fc), horizon = C(0x93d2f8),
                cloudLight = C(0xffffff), cloudShade = C(0xc4e2fb), treeTint = new Color(0.88f, 0.9f, 0.9f), treeHaze = 0.05f,
                sunColor = C(0xfff8d0), glowColor = C(0xffffff), glowStrength = 0.16f, stars = 0.0f,
                lightColor = C(0xfff0d8), lightIntensity = 1.1f, ambient = C(0x9fb0c4) },
            new SkyPhase { name = "Sunset", zenith = C(0xaa4a67), mid = C(0xd55d5e), low = C(0xf47451), horizon = C(0xfa963a),
                cloudLight = C(0xffc9a0), cloudShade = C(0xe07f78), treeTint = new Color(0.62f, 0.7f, 0.76f), treeHaze = 0.14f,
                sunColor = C(0xffd070), glowColor = C(0xffd060), glowStrength = 0.6f, stars = 0.1f,
                lightColor = C(0xffb070), lightIntensity = 0.85f, ambient = C(0xa87868) },
            new SkyPhase { name = "Dusk", zenith = C(0x1b2876), mid = C(0x443188), low = C(0x824491), horizon = C(0xa25286),
                cloudLight = C(0xa878b8), cloudShade = C(0x5e4a98), treeTint = new Color(0.32f, 0.45f, 0.66f), treeHaze = 0.08f,
                sunColor = C(0xffb060), glowColor = C(0xff9a80), glowStrength = 0.15f, stars = 0.75f,
                lightColor = C(0x9a8cd0), lightIntensity = 0.45f, ambient = C(0x50487a) },
            new SkyPhase { name = "Midnight", zenith = C(0x072659), mid = C(0x0a2e69), low = C(0x113a79), horizon = C(0x174688),
                cloudLight = C(0x3a5a9a), cloudShade = C(0x22407c), treeTint = new Color(0.22f, 0.46f, 0.74f), treeHaze = 0.05f,
                sunColor = C(0xffb060), glowColor = C(0x000000), glowStrength = 0.0f, stars = 1.0f,
                lightColor = C(0x6f8fd0), lightIntensity = 0.3f, ambient = C(0x2c3c64) },
            new SkyPhase { name = "Predawn", zenith = C(0x23336d), mid = C(0x4b4884), low = C(0x78578a), horizon = C(0xb0647f),
                cloudLight = C(0x8f78ac), cloudShade = C(0x4f4a88), treeTint = new Color(0.42f, 0.58f, 0.74f), treeHaze = 0.1f,
                sunColor = C(0xffb060), glowColor = C(0xff9a8a), glowStrength = 0.35f, stars = 0.6f,
                lightColor = C(0xa090c8), lightIntensity = 0.4f, ambient = C(0x5a5078) },
        };
    }

    [ContextMenu("Reset Phases To Defaults")]
    void ResetPhases()
    {
        phases = DefaultPhases();
        Apply(previewTime);
    }
}
