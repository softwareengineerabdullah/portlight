// Tolak Studio "premium minimal" yüzey (URP): yumuşak yarı-lambert ışık, renkli gölge tonu, hafif gölge,
// yüksekliğe göre ince ton geçişi (zemine yakın biraz koyu), sis. Kenar çizgisi yok.
Shader "Tolak/Minimal"
{
    Properties
    {
        _BaseColor ("Renk", Color) = (0.95,0.93,0.9,1)
        _ShadeColor ("Gölge tonu (çarpan)", Color) = (0.72,0.74,0.86,1)
        _ShadowStrength ("Gölge gücü", Range(0,1)) = 0.45
        _Wrap ("Işık sarması", Range(0,1)) = 0.35
        _HeightMin ("Yükseklik alt", Float) = 0
        _HeightMax ("Yükseklik üst", Float) = 5
        _HeightDark ("Alt koyuluk", Range(0,0.5)) = 0.12
        _GlowColor ("Parlama rengi", Color) = (1,0.85,0.6,1)
        _Glow ("Sürekli parlama", Range(0,1)) = 0
        _GeceParla ("Gece parlaması", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _ShadeColor, _GlowColor; half _ShadowStrength, _Wrap, _HeightMin, _HeightMax, _HeightDark, _Glow, _GeceParla;
        CBUFFER_END
        // gün döngüsü (GunDongusu.cs) tarafından ayarlanan global değerler
        half _TolakGece; half4 _TolakGeceRenk;
        ENDHLSL
        Pass
        {
            Name "MinimalForward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct A { float4 pos : POSITION; float3 n : NORMAL; };
            struct V { float4 pos : SV_POSITION; float3 wn : TEXCOORD0; float3 wp : TEXCOORD1; half fog : TEXCOORD2; };
            V vert (A i) { V o; VertexPositionInputs p = GetVertexPositionInputs(i.pos.xyz); o.pos = p.positionCS; o.wp = p.positionWS; o.wn = TransformObjectToWorldNormal(i.n); o.fog = ComputeFogFactor(p.positionCS.z); return o; }
            half4 frag (V i) : SV_Target
            {
                float3 n = normalize(i.wn);
                Light L = GetMainLight(TransformWorldToShadowCoord(i.wp));
                half d = saturate((dot(n, L.direction) + _Wrap) / (1 + _Wrap));
                d = smoothstep(0, 1, d);
                half sh = lerp(1, L.shadowAttenuation, _ShadowStrength);
                half3 col = _BaseColor.rgb * lerp(_ShadeColor.rgb, half3(1,1,1), d * sh);
                col *= lerp(half3(1,1,1), L.color, 0.35);
                col += _BaseColor.rgb * SampleSH(n) * 0.12;
                half h = saturate((i.wp.y - _HeightMin) / max(0.01, _HeightMax - _HeightMin));
                col *= 1 - _HeightDark * (1 - h);
                col = lerp(col, col * _TolakGeceRenk.rgb, _TolakGece);
                half g = saturate(_Glow + _GeceParla * _TolakGece);
                col = lerp(col, _GlowColor.rgb, g);
                return half4(MixFog(col, i.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
