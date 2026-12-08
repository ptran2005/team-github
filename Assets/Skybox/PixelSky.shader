// Pixel-art time-of-day skybox for Jungle Cafe.
// Banded colour gradient + stars + sun/moon sprites + two cloud layers + jungle treeline.
// All values are driven at runtime by JungleSkyController.
Shader "JungleCafe/PixelSky"
{
    Properties
    {
        [Header(Gradient)]
        _ZenithColor ("Zenith", Color) = (0.17, 0.79, 0.99, 1)
        _MidColor ("Mid", Color) = (0.36, 0.85, 0.99, 1)
        _LowColor ("Low", Color) = (0.51, 0.90, 0.99, 1)
        _HorizonColor ("Horizon", Color) = (0.63, 0.95, 0.98, 1)
        _Bands ("Colour Bands (0 = smooth)", Range(0, 64)) = 28

        [Header(Sun and Moon)]
        [NoScaleOffset] _SunTex ("Sun Sprite", 2D) = "white" {}
        _SunColor ("Sun Tint", Color) = (1, 1, 1, 1)
        _SunDir ("Sun Direction", Vector) = (0, 0.8, 0.6, 0)
        _SunSize ("Sun Size", Range(0.02, 0.6)) = 0.17
        _GlowColor ("Sun Glow (A = strength)", Color) = (1, 1, 1, 0.15)
        _GlowPower ("Sun Glow Tightness", Range(1, 32)) = 6
        [NoScaleOffset] _MoonTex ("Moon Sprite", 2D) = "white" {}
        _MoonDir ("Moon Direction", Vector) = (0, -1, 0, 0)
        _MoonSize ("Moon Size", Range(0.02, 0.6)) = 0.15

        [Header(Stars)]
        [NoScaleOffset] _StarTex ("Stars (tiling)", 2D) = "black" {}
        _StarAlpha ("Star Brightness", Range(0, 1)) = 0
        _StarTiling ("Star Tiling (X around, Y up)", Vector) = (8, 3, 0, 0)

        [Header(Clouds)]
        [NoScaleOffset] _CloudTex ("Cloud Strip", 2D) = "black" {}
        _CloudLight ("Cloud Light", Color) = (1, 1, 1, 1)
        _CloudShade ("Cloud Shade", Color) = (0.82, 0.95, 0.99, 1)
        _CloudAlpha ("Cloud Opacity", Range(0, 1)) = 1
        _CloudSpeed ("Cloud Drift Speed", Range(-0.05, 0.05)) = 0.004

        [Header(Treeline)]
        [NoScaleOffset] _TreeTex ("Treeline Strip", 2D) = "black" {}
        _TreeTint ("Tree Tint (A = opacity)", Color) = (1, 1, 1, 1)
        _TreeHaze ("Tree Haze (A = amount)", Color) = (0.63, 0.95, 0.98, 0.05)
        _TreeTiling ("Tree Repeats Around", Float) = 3
        _TreeRange ("Tree Min / Max Elevation (deg)", Vector) = (-4, 11, 0, 0)
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            #define SKY_PI 3.14159265

            sampler2D _SunTex, _MoonTex, _StarTex, _CloudTex, _TreeTex;
            fixed4 _ZenithColor, _MidColor, _LowColor, _HorizonColor;
            fixed4 _SunColor, _GlowColor, _CloudLight, _CloudShade, _TreeTint, _TreeHaze;
            float4 _SunDir, _MoonDir, _StarTiling, _TreeRange;
            float _Bands, _SunSize, _MoonSize, _GlowPower, _StarAlpha, _CloudAlpha, _CloudSpeed, _TreeTiling;

            struct appdata
            {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            // All blending is done in gamma space so the result looks the same in
            // Linear and Gamma projects (and matches the pixel-art palette exactly).
            float3 G(float3 c)
            {
            #ifdef UNITY_COLORSPACE_GAMMA
                return c;
            #else
                return LinearToGammaSpace(c);
            #endif
            }

            float hash21(float2 p)
            {
                return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453);
            }

            // A camera-facing square sprite placed at direction sdir.
            fixed4 skySprite(sampler2D tex, float3 d, float3 sdir, float size)
            {
                float3 right = normalize(cross(float3(0, 1, 0), sdir));
                float3 up = cross(sdir, right);
                float2 p = float2(dot(d, right), dot(d, up)) / size + 0.5;
                float inside = step(0, p.x) * step(p.x, 1) * step(0, p.y) * step(p.y, 1) * step(0, dot(d, sdir));
                fixed4 c = tex2Dlod(tex, float4(clamp(p, 0.001, 0.999), 0, 0));
                c.a *= inside;
                return c;
            }

            fixed4 cloudLayer(float u, float el, float elMin, float elMax, float offset)
            {
                float v = (el - elMin) / (elMax - elMin);
                float inside = step(0, v) * step(v, 1);
                fixed4 c = tex2Dlod(_CloudTex, float4(u * 2 + offset, clamp(v, 0.004, 0.996), 0, 0));
                c.a *= inside;
                return c;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float el = asin(clamp(d.y, -1, 1));
                float u = atan2(d.x, d.z) / (2 * SKY_PI) + 0.5;

                // banded gradient: horizon -> low -> mid -> zenith
                float f = pow(saturate(el / (SKY_PI * 0.5)), 0.55);
                if (_Bands > 0.5) f = floor(f * _Bands + 0.5) / _Bands;
                float3 col = lerp(G(_HorizonColor.rgb), G(_LowColor.rgb), saturate(f * 3));
                col = lerp(col, G(_MidColor.rgb), saturate(f * 3 - 1));
                col = lerp(col, G(_ZenithColor.rgb), saturate(f * 3 - 2));

                // stars
                float2 suv = float2(u * _StarTiling.x, el / (SKY_PI * 0.5) * _StarTiling.y);
                float3 st = G(tex2Dlod(_StarTex, float4(suv, 0, 0)).rgb);
                float tw = 0.75 + 0.25 * sin(_Time.y * 2.5 + hash21(floor(suv * 256)) * 6.2831);
                col += st * (_StarAlpha * tw * saturate(el * 8));

                // sun glow
                float3 sunDir = normalize(_SunDir.xyz);
                float g = pow(saturate(dot(d, sunDir)), _GlowPower);
                if (_Bands > 0.5) g = floor(g * 8 + 0.5) / 8;
                col += G(_GlowColor.rgb) * (_GlowColor.a * g);

                // sun and moon
                fixed4 s = skySprite(_SunTex, d, sunDir, _SunSize);
                col = lerp(col, G(s.rgb) * G(_SunColor.rgb), s.a);
                fixed4 m = skySprite(_MoonTex, d, normalize(_MoonDir.xyz), _MoonSize);
                col = lerp(col, G(m.rgb), m.a);

                // clouds (two drifting layers)
                float drift = _Time.y * _CloudSpeed;
                float3 cShade = G(_CloudShade.rgb);
                float3 cLight = G(_CloudLight.rgb);
                fixed4 c1 = cloudLayer(u, el, 0.17, 0.56, drift);
                col = lerp(col, lerp(cShade, cLight, G(c1.rgb).r), c1.a * _CloudAlpha);
                fixed4 c2 = cloudLayer(u, el, 0.50, 0.89, 0.37 + drift * 0.6);
                col = lerp(col, lerp(cShade, cLight, G(c2.rgb).r), c2.a * _CloudAlpha);

                // jungle treeline (bottom row of the strip continues down as ground)
                float tmin = radians(_TreeRange.x);
                float tmax = radians(_TreeRange.y);
                float tv = (el - tmin) / (tmax - tmin);
                fixed4 t = tex2Dlod(_TreeTex, float4(u * _TreeTiling, clamp(tv, 0.004, 0.996), 0, 0));
                float3 tc = lerp(G(t.rgb) * G(_TreeTint.rgb), G(_TreeHaze.rgb), _TreeHaze.a);
                col = lerp(col, tc, t.a * step(tv, 1) * _TreeTint.a);

            #ifndef UNITY_COLORSPACE_GAMMA
                col = GammaToLinearSpace(saturate(col));
            #endif
                return fixed4(col, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
