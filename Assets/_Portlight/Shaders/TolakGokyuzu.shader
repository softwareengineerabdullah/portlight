// Degrade gökyüzü (skybox): üst / ufuk / alt renkleri, yumuşak geçiş.
Shader "Tolak/Gokyuzu"
{
    Properties { _Top ("Üst", Color) = (0.95,0.85,0.78,1) _Horizon ("Ufuk", Color) = (0.93,0.91,0.88,1) _Bottom ("Alt", Color) = (0.62,0.76,0.77,1) _Exp ("Geçiş", Range(0.2,4)) = 1.2 }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            half4 _Top, _Horizon, _Bottom; half _Exp;
            struct A { float4 pos : POSITION; }; struct V { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            V vert (A i) { V o; o.pos = TransformObjectToHClip(i.pos.xyz); o.dir = i.pos.xyz; return o; }
            half4 frag (V i) : SV_Target { float y = normalize(i.dir).y; half3 c = y > 0 ? lerp(_Horizon.rgb, _Top.rgb, pow(saturate(y), 1 / _Exp)) : lerp(_Horizon.rgb, _Bottom.rgb, pow(saturate(-y), 1 / _Exp)); return half4(c, 1); }
            ENDHLSL
        }
    }
}
