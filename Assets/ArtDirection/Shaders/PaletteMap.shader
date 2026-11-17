// friend.exe - palette lookup for role-indexed pixel art (uGUI Image material).
//
// Source textures (Tools/graphics/pixkit.py) store semantics, not colours:
//   R = role*16+8 (0..15)   G = contamination order   B = geometry reveal order   A = coverage
// Import them with sRGB OFF and point filtering (ArtImportSettings does this).
//
// _PalA  current palette (16x1)          _PalB  transition target, crossfaded with an ordered dither
// _PalC  contamination palette            _Contamination spreads _PalC across G-order with a dithered frontier
// _Reveal  shows overlay pixels whose B-order <= _Reveal (dithered)
// _MirrorHalf  mirrors the left half onto the right (facial symmetry control)
//
// Outline mode (_Outline > 0): the same art drawn as a dark silhouette with a thin coloured inner edge.
//   _Outline 1 = silhouette + edge   2 = features (flat edge colour, for kept faces)
//   _OutlineColor / _OutlineColor2 (migrates in from the top by _Migrate)   _FillColor (alpha = shadow opacity)
//   _Thick 1-3 px   _Silhouette 1 = no coloured edge   _KeepRole + _Inner = interior lines kept from that role
//   _SolidMask  bit i set = role i is solid (default all)
//   _Warp  almost-right silhouettes (rows shift by <= 1 art px)   _Frag + _FxStep  Day-5 slipped slices (stepped, <= 2.5 Hz)
//   _Erase  Day-5 missing portions of a silhouette (short slices, one side)
//   _Cover  ordered-dither coverage 0..1 (ghost duplicates)
Shader "FriendExe/PaletteMap"
{
    Properties
    {
        [PerRendererData] _MainTex ("Index map", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _PalA ("Palette", 2D) = "white" {}
        _PalB ("Transition palette", 2D) = "white" {}
        _PalC ("Contamination palette", 2D) = "white" {}
        _Transition ("Transition", Range(0,1)) = 0
        _Contamination ("Contamination", Range(0,1)) = 0
        _Reveal ("Reveal", Range(0,1)) = 1
        _MirrorHalf ("Mirror left half", Float) = 0

        _Outline ("Outline mode", Float) = 0
        _OutlineColor ("Outline colour", Color) = (1,1,1,1)
        _OutlineColor2 ("Migrating outline colour", Color) = (1,1,1,1)
        _FillColor ("Silhouette fill", Color) = (0.05,0.03,0.07,1)
        _Migrate ("Outline migration", Range(0,1)) = 0
        _Thick ("Outline thickness", Float) = 1
        _Silhouette ("Silhouette only", Float) = 0
        _KeepRole ("Interior line role", Float) = -1
        _Inner ("Interior lines", Range(0,1)) = 0
        _SolidMask ("Solid role mask", Float) = 65535
        _Warp ("Warp", Range(0,1)) = 0
        _WarpSeed ("Warp seed", Float) = 0
        _Frag ("Fragmentation", Range(0,1)) = 0
        _Erase ("Missing portions", Range(0,1)) = 0
        _Cover ("Dither coverage", Range(0,1)) = 1

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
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
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT

            struct appdata_t { float4 vertex : POSITION; float4 color : COLOR; float2 texcoord : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 texcoord : TEXCOORD0; float4 worldPosition : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            sampler2D _MainTex; float4 _MainTex_TexelSize;
            sampler2D _PalA, _PalB, _PalC;
            fixed4 _Color;
            float _Transition, _Contamination, _Reveal, _MirrorHalf;
            float _FxDitherTransition;   // global, set by ArtDirector
            float _FxStep;               // global, stepped time for fragmentation (changes <= 2.5x a second)
            float _Outline, _Migrate, _Thick, _Silhouette, _KeepRole, _Inner, _SolidMask, _Warp, _WarpSeed, _Frag, _Erase, _Cover;
            fixed4 _OutlineColor, _OutlineColor2, _FillColor;
            float4 _ClipRect;

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            float Bayer4(float2 p)
            {
                const float m[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
                int x = (int)fmod(p.x, 4.0);
                int y = (int)fmod(p.y, 4.0);
                return m[y * 4 + x] / 16.0;
            }

            float Hash11(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

            // art pixels to shift this row by (whole pixels only: the silhouette stays a pixel-art silhouette)
            float RowShift(float2 uv)
            {
                float row = floor((1.0 - uv.y) * _MainTex_TexelSize.w);
                float s = 0;
                if (_Warp > 0.001) s += floor(_Warp * 1.6 * sin(row * 0.43 + _WarpSeed) + 0.5);
                if (_Frag > 0.001)
                {
                    // whole 3-row slices of the silhouette slip sideways by a few pixels (readable, not shredded)
                    float band = floor(row / 3.0);
                    float h = Hash11(float2(band, _WarpSeed + _FxStep));
                    if (h < _Frag * 0.18) s += floor((Hash11(float2(band + 7.0, _WarpSeed + _FxStep)) - 0.5) * (4.0 + 6.0 * _Frag) + 0.5);
                }
                return s;
            }

            float Solid(float2 uv)
            {
                if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0) return 0.0;
                float4 s = tex2D(_MainTex, uv);
                if (s.a < 0.5) return 0.0;
                int idx = (int)floor(s.r * 255.0 / 16.0);
                return fmod(floor(_SolidMask / exp2((float)idx)), 2.0);
            }

            fixed4 OutlineFrag(v2f i, float2 uv)
            {
                float2 tx = _MainTex_TexelSize.xy;
                uv.x += RowShift(uv) * tx.x;
                float4 t = tex2D(_MainTex, uv);
                float2 px = floor(float2(uv.x, 1.0 - uv.y) * _MainTex_TexelSize.zw);
                float b = Bayer4(px);
                if (_Cover < 0.999) clip(_Cover - b - 0.0001);
                float reveal = t.b * 255.0;
                if (reveal > 0.5) clip(_Reveal * 272.0 - 8.0 - (reveal + (b - 0.5) * 16.0));
                if (Solid(uv) < 0.5) clip(-1);
                if (_Erase > 0.001)
                {
                    // missing portions: a short slice of the silhouette, one side only, is simply not there
                    float band = floor(px.y / 4.0);
                    float h = Hash11(float2(band + 31.0, _WarpSeed + _FxStep));
                    float side = Hash11(float2(band + 57.0, _WarpSeed));
                    if (h < _Erase * 0.12 && (side < 0.5 ? uv.x < 0.5 : uv.x >= 0.5)) clip(-1);
                }

                fixed4 col;
                if (_Outline > 1.5)
                {
                    col = _OutlineColor;                       // kept facial features: flat, edge-coloured
                }
                else
                {
                    float e = 0;
                    [unroll] for (int k = 1; k <= 3; k++)
                    {
                        float on = step((float)k, _Thick + 0.01);
                        e = max(e, on * (1.0 - Solid(uv + float2(tx.x * k, 0))));
                        e = max(e, on * (1.0 - Solid(uv - float2(tx.x * k, 0))));
                        e = max(e, on * (1.0 - Solid(uv + float2(0, tx.y * k))));
                        e = max(e, on * (1.0 - Solid(uv - float2(0, tx.y * k))));
                    }
                    fixed4 edgeCol = _OutlineColor;
                    if (_Migrate > 0.001 && (1.0 - uv.y) + (b - 0.5) * 0.14 < _Migrate) edgeCol = _OutlineColor2;
                    col = _FillColor;
                    if (_Silhouette < 0.5)
                    {
                        if (e > 0.5) col = fixed4(edgeCol.rgb, 1);
                        else if (_KeepRole >= 0.0 && _Inner > 0.001)
                        {
                            float idx = floor(t.r * 255.0 / 16.0);
                            // interior lines: continuous (no dither), dimmer than the edge so the silhouette leads
                            if (abs(idx - _KeepRole) < 0.5) col = fixed4(edgeCol.rgb * lerp(0.28, 0.6, _Inner), 1);
                        }
                    }
                }
                col *= i.color;
                #ifdef UNITY_UI_CLIP_RECT
                col.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                return col;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.texcoord;
                if (_Outline > 0.5) return OutlineFrag(i, uv);
                if (_MirrorHalf > 0.5 && uv.x > 0.5) uv.x = 1.0 - uv.x;
                float4 t = tex2D(_MainTex, uv);
                clip(t.a - 0.5);

                // art-pixel coordinate (top-left origin like the generator) for stable dithers
                float2 px = floor(float2(uv.x, 1.0 - uv.y) * _MainTex_TexelSize.zw);
                float b = Bayer4(px);

                float reveal = t.b * 255.0;
                if (reveal > 0.5) clip(_Reveal * 272.0 - 8.0 - (reveal + (b - 0.5) * 16.0));

                float idx = floor(t.r * 255.0 / 16.0);
                float2 pu = float2((idx + 0.5) / 16.0, 0.5);
                fixed4 col = tex2D(_PalA, pu);
                fixed4 colB = tex2D(_PalB, pu);
                // global: 1 = ordered-dither dissolve (pixel-art crossfade), 0 = smooth palette blend
                if (_FxDitherTransition > 0.5) { if (b < _Transition) col = colB; }
                else col = lerp(col, colB, _Transition);
                float order = t.g * 255.0;
                if (order + (b - 0.5) * 16.0 < _Contamination * 263.0 - 4.0) col = tex2D(_PalC, pu);

                col.a = 1;
                col *= i.color;
                #ifdef UNITY_UI_CLIP_RECT
                col.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                return col;
            }
            ENDCG
        }
    }
}
