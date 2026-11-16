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

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.texcoord;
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
