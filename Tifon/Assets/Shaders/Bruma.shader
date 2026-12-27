Shader "Tifon/Bruma" {
 SubShader{
 Tags{"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
 Pass{
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct InputV{float4 pos:POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
 struct OutV{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
 OutV vert(InputV i){OutV o;o.pos=TransformObjectToHClip(i.pos.xyz);o.uv=i.uv;o.color=i.color;return o;}
 half4 frag(OutV i):SV_Target{
    float2 p=i.uv*2-1;half alpha=saturate(1-dot(p,p));
    return half4(i.color.rgb,i.color.a*alpha*alpha);
 }
 ENDHLSL
 }
 }
}
