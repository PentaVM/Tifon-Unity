Shader "Tifon/Horda" {
 Properties {
  _MainTex("Albedo",2D)="white"{}
  _Normal("Normal",2D)="bump"{}
  _Poses("Poses",2D)="white"{}
  _Row("Fotograma",Float)=0
  _Cutoff("Recorte",Float)=0
 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 HLSLINCLUDE
 #include "Luz.hlsl"
 TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
 TEXTURE2D(_Normal);SAMPLER(sampler_Normal);
 TEXTURE2D(_Poses);SAMPLER(sampler_Poses);
 float4 _Poses_TexelSize;
 float _Cutoff;
 UNITY_INSTANCING_BUFFER_START(Mov)
 UNITY_DEFINE_INSTANCED_PROP(float,_Row)
 UNITY_INSTANCING_BUFFER_END(Mov)
 struct InputV {float3 p:POSITION;float3 n:NORMAL;float4 t:TANGENT;float2 uv:TEXCOORD0;float4 bone:TEXCOORD1;float4 w:TEXCOORD2;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct OutputV {float4 pos:SV_POSITION;float3 normal:TEXCOORD0;float3 wp:TEXCOORD1;float2 uv:TEXCOORD2;float4 tangent:TEXCOORD3;float fog:TEXCOORD4;};
 OutputV skin(InputV a){
    UNITY_SETUP_INSTANCE_ID(a);
    float row=UNITY_ACCESS_INSTANCED_PROP(Mov,_Row);
    float4 x=0,y=0,z=0;
    [unroll] for(int j=0;j<4;j++){
      if(a.w[j]<.002)continue;
      float2 q=float2(a.bone[j]*3+.5,row+.5)*_Poses_TexelSize.xy;
      float2 d=float2(_Poses_TexelSize.x,0);
      x+=SAMPLE_TEXTURE2D_LOD(_Poses,sampler_Poses,q,0)*a.w[j];
      y+=SAMPLE_TEXTURE2D_LOD(_Poses,sampler_Poses,q+d,0)*a.w[j];
      z+=SAMPLE_TEXTURE2D_LOD(_Poses,sampler_Poses,q+2*d,0)*a.w[j];
    }
    float3x3 r=float3x3(x.xyz,y.xyz,z.xyz);
    OutputV o;float3 flip=float3(-1,1,1);
    o.wp=TransformObjectToWorld((mul(r,a.p)+float3(x.w,y.w,z.w))*flip);
    o.pos=TransformWorldToHClip(o.wp);o.normal=TransformObjectToWorldNormal(mul(r,a.n)*flip);
    o.tangent=float4(TransformObjectToWorldDir(mul(r,a.t.xyz)*flip),-a.t.w);
    o.uv=a.uv;o.fog=ComputeFogFactor(o.pos.z);return o;
 }
 half4 body(OutputV i):SV_Target{
    half4 a=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
    clip(a.a-_Cutoff);
    half3 t=SAMPLE_TEXTURE2D(_Normal,sampler_Normal,i.uv).xyz*2-1;
    half3 n=normalize(i.normal*t.z+i.tangent.xyz*t.x+cross(i.normal,i.tangent.xyz)*t.y*i.tangent.w);
    return half4(MixFog(iluminar(i.wp,n,a.rgb,.64,0),i.fog),1);
 }
 half4 depth(OutputV i):SV_Target{clip(SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).a-_Cutoff);return 0;}
 ENDHLSL
 Pass{
 Tags {"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex skin
 #pragma fragment body
 #pragma multi_compile_instancing
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
 #pragma multi_compile_fog
 ENDHLSL
 }
 Pass{
 Tags {"LightMode"="ShadowCaster"}
 ColorMask 0
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex skin
 #pragma fragment depth
 #pragma multi_compile_instancing
 ENDHLSL
 }
 }
}
