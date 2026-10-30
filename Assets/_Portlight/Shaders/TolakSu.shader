// Portlight deniz: kıyıdan açığa renk geçişi (sığ → derin), çok hafif hareketli parıltı çizgileri, yumuşak gölge, sis.
Shader "Tolak/Su"
{
    Properties
    {
        _Shallow ("Sığ renk", Color) = (0.56,0.77,0.76,1)
        _Deep ("Derin renk", Color) = (0.25,0.5,0.54,1)
        _ShoreZ ("Kıyı çizgisi (dünya z)", Float) = 0
        _Fade ("Derinleşme mesafesi", Float) = 14
        _Glint ("Parıltı rengi", Color) = (1,0.98,0.93,1)
        _GlintAmount ("Parıltı", Range(0,1)) = 0.35
        _ShadowStrength ("Gölge", Range(0,1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "SuForward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow, _Deep, _Glint; half _ShoreZ, _Fade, _GlintAmount, _ShadowStrength;
            CBUFFER_END
            half _TolakGece; half4 _TolakGeceRenk;
            struct A { float4 pos : POSITION; float3 n : NORMAL; };
            struct V { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; half fog : TEXCOORD1; };
            V vert (A i) { V o; VertexPositionInputs p = GetVertexPositionInputs(i.pos.xyz); o.pos = p.positionCS; o.wp = p.positionWS; o.fog = ComputeFogFactor(p.positionCS.z); return o; }
            half4 frag (V i) : SV_Target
            {
                half d = saturate((i.wp.z - _ShoreZ) / _Fade); d = pow(d, 0.7);
                half3 col = lerp(_Shallow.rgb, _Deep.rgb, d);
                // ince, seyrek parıltı çizgileri (yatay, yavaş kayan)
                float t = _Time.y;
                // yatay, uzunlukları değişen ışık çizgileri (nokta deseni oluşmasın diye tek eksende ince bant + yavaş maske)
                float bant = sin(i.wp.z * 5.3 + sin(i.wp.x * 0.37 + t * 0.25) * 2.2 + t * 0.45);
                float maske = sin(i.wp.x * 0.29 + i.wp.z * 0.47 + t * 0.15) * sin(i.wp.x * 0.13 - i.wp.z * 0.21 - t * 0.1);
                half glint = smoothstep(0.992, 0.9995, bant) * smoothstep(0.25, 0.7, maske) * _GlintAmount * (1 - d * 0.4);
                col = lerp(col, _Glint.rgb, glint);
                Light L = GetMainLight(TransformWorldToShadowCoord(i.wp));
                col *= lerp(1, L.shadowAttenuation, _ShadowStrength);
                col *= lerp(half3(1,1,1), L.color, 0.25);
                col = lerp(col, col * _TolakGeceRenk.rgb, _TolakGece);
                return half4(MixFog(col, i.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
