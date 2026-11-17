// friend.exe - display pass for the low-resolution art render texture (uGUI RawImage material).
// Every effect is optional and restrained by default. Flicker/noise are slow and low-amplitude
// (no rapid flashing). Screen glitches (_Glitch) are Day 5 only (CLAUDE.md): ScreenEffect only passes a value on Day 5.
// The glitch is slices of rows tearing sideways with a chroma split, re-rolled at most 2.5 times a second; no large luminance flips.
//
//  _ArtSize      render-texture size in art pixels (xy)
//  _Barrel       wide-angle / CRT curvature           _Scan       scanline darkness per art pixel row
//  _Glow         soft phosphor bloom of bright pixels _Vignette   corner darkening
//  _Flicker      slow brightness breathing            _Noise      analog video grain + tracking line
//  _Fidelity     1 = full colour, 0 = few levels, washed (cheap camera)
//  _Bleed        horizontal chroma bleed (VHS)        _Connection PlayPal presence: ghosting, mesh, halo
Shader "FriendExe/ScreenFX"
{
    Properties
    {
        [PerRendererData] _MainTex ("Art", 2D) = "black" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _ArtSize ("Art size", Vector) = (320,180,0,0)
        _Barrel ("Barrel", Range(0,1)) = 0
        _Scan ("Scanlines", Range(0,1)) = 0
        _Glow ("Glow", Range(0,1)) = 0
        _Vignette ("Vignette", Range(0,1)) = 0
        _Flicker ("Flicker", Range(0,1)) = 0
        _Noise ("Noise", Range(0,1)) = 0
        _Fidelity ("Colour fidelity", Range(0,1)) = 1
        _Bleed ("Chroma bleed", Range(0,1)) = 0
        _Connection ("Connection", Range(0,1)) = 0
        _Glitch ("Screen glitch (Day 5 only)", Range(0,1)) = 0
        _PalColor ("PlayPal colour", Color) = (0.588,0.224,0.831,1)
        _HumanColor ("Human colour", Color) = (0.933,0.345,0.122,1)
        _FxTime ("Time", Float) = 0

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t { float4 vertex : POSITION; float4 color : COLOR; float2 texcoord : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 texcoord : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            sampler2D _MainTex;
            fixed4 _Color, _PalColor, _HumanColor;
            float4 _ArtSize;
            float _Barrel, _Scan, _Glow, _Vignette, _Flicker, _Noise, _Fidelity, _Bleed, _Connection, _FxTime, _Glitch;

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

            float3 Art(float2 uv)
            {
                // nearest art pixel (render texture is point filtered, but be explicit)
                float2 p = (floor(uv * _ArtSize.xy) + 0.5) / _ArtSize.xy;
                return tex2D(_MainTex, p).rgb;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.texcoord;
                float aspect = _ArtSize.x / _ArtSize.y;

                // wide-angle barrel (security camera / CRT glass)
                float2 c = uv * 2.0 - 1.0;
                float2 cc = c * float2(1.0, 1.0 / aspect);
                float r2 = dot(cc, cc);
                c *= 1.0 + _Barrel * r2 * 0.42;
                c /= 1.0 + _Barrel * 0.30;
                uv = c * 0.5 + 0.5;
                float inside = step(0.0, uv.x) * step(uv.x, 1.0) * step(0.0, uv.y) * step(uv.y, 1.0);

                float2 texel = 1.0 / _ArtSize.xy;

                // Day 5: slices of the picture tear sideways and split into colour fringes (stepped, <= 2.5 Hz)
                float gtear = 0;
                if (_Glitch > 0.001)
                {
                    float gstep = floor(_FxTime * 2.5);
                    float band = floor(uv.y * _ArtSize.y / 7.0);
                    float h = Hash(float2(band, gstep));
                    gtear = step(h, _Glitch * 0.07);          // a few thin slices, not the whole picture
                    float d = (Hash(float2(band + 3.0, gstep)) - 0.5) * 2.0 * (2.0 + 6.0 * _Glitch);
                    uv.x += gtear * d * texel.x;
                }
                float3 col = Art(uv);
                if (gtear > 0.5)
                {
                    float sp = texel.x * 0.75;                    // a faint fringe, not RGB interference
                    col = float3(Art(uv + float2(sp, 0)).r, col.g, Art(uv - float2(sp, 0)).b);
                }

                // chroma bleed: smear red/blue sideways by up to ~1.5 art pixels
                if (_Bleed > 0.001)
                {
                    float3 l = Art(uv - float2(texel.x * 1.5 * _Bleed, 0));
                    float3 r = Art(uv + float2(texel.x * 1.5 * _Bleed, 0));
                    col = float3(lerp(col.r, l.r, 0.6 * _Bleed), col.g, lerp(col.b, r.b, 0.6 * _Bleed));
                }

                // PlayPal presence: a slow purple ghost of the image, offset and breathing
                float t = _FxTime;
                if (_Connection > 0.001)
                {
                    float2 off = float2(sin(t * 0.7), cos(t * 0.5)) * texel * (1.0 + 3.0 * _Connection);
                    float3 ghost = Art(uv + off);
                    float gl = dot(ghost, float3(0.299, 0.587, 0.114));
                    col = lerp(col, max(col, _PalColor.rgb * gl * 1.6), 0.45 * _Connection);
                }

                // glow: bright-pass bloom from 12 neighbouring art pixels
                if (_Glow > 0.001)
                {
                    float3 acc = 0;
                    [unroll] for (int k = 0; k < 12; k++)
                    {
                        float a = k * 0.5236;
                        float rad = (k % 2 == 0) ? 1.5 : 3.0;
                        float3 s = Art(uv + float2(cos(a), sin(a)) * texel * rad);
                        float lum = dot(s, float3(0.299, 0.587, 0.114));
                        acc += s * smoothstep(0.45, 1.0, lum);
                    }
                    col += acc / 12.0 * _Glow * 1.4;
                }

                // reduced colour fidelity: fewer levels + washed-out cheap-camera response
                if (_Fidelity < 0.999)
                {
                    float levels = lerp(3.0, 24.0, _Fidelity);
                    float lum = dot(col, float3(0.299, 0.587, 0.114));
                    col = lerp(float3(lum, lum, lum), col, lerp(0.35, 1.0, _Fidelity));
                    col = floor(col * levels + 0.5) / levels;
                    col = lerp(col, col * 0.9 + 0.06, 1.0 - _Fidelity);
                }

                float2 artPx = uv * _ArtSize.xy;

                // Connection mesh: thin purple grid over the image, strongest in mid-tones
                if (_Connection > 0.001)
                {
                    float2 g = frac(artPx / 8.0);
                    float line1 = step(g.x, 1.0 / 8.0) + step(g.y, 1.0 / 8.0);
                    float lum = dot(col, float3(0.299, 0.587, 0.114));
                    col = lerp(col, _PalColor.rgb, saturate(line1) * 0.22 * _Connection * (1.0 - lum * 0.5));
                    // halo from where the screen (the viewer) is: bottom centre
                    float h = 1.0 - saturate(length((uv - float2(0.5, -0.05)) * float2(aspect, 1.0)) / 1.25);
                    float breathe = 0.85 + 0.15 * sin(t * 1.2);
                    col += _PalColor.rgb * h * h * 0.35 * _Connection * breathe;
                }

                // analog noise: grain (changes 12x a second) + a slow rolling tracking band
                if (_Noise > 0.001)
                {
                    float frame = floor(t * 12.0);
                    float n = Hash(floor(artPx) + frame * 17.0) - 0.5;
                    col += n * 0.16 * _Noise;
                    float band = frac(uv.y * 0.6 - t * 0.05);
                    col += smoothstep(0.0, 0.03, band) * smoothstep(0.08, 0.03, band) * 0.10 * _Noise;
                }

                // scanlines: darken the lower part of each art-pixel row
                if (_Scan > 0.001)
                {
                    float f = frac(artPx.y);
                    col *= 1.0 - _Scan * 0.45 * smoothstep(0.55, 0.95, f);
                }

                // vignette
                if (_Vignette > 0.001)
                {
                    float v = length(cc * float2(1.0, aspect) * 0.5 * float2(1.0, 1.0 / aspect));
                    col *= 1.0 - _Vignette * smoothstep(0.35, 1.1, length(c * float2(1.0, 0.9)));
                }

                // slow flicker (< 1 Hz breathing, never a flash)
                col *= 1.0 - _Flicker * 0.06 * (0.5 + 0.5 * sin(t * 2.1) * sin(t * 0.37));

                col *= inside;
                return fixed4(saturate(col), 1.0) * i.color;
            }
            ENDCG
        }
    }
}
