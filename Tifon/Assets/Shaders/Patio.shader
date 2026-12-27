Shader "Tifon/Patio" {
 Properties {
  _MainTex("Textura",2D)="white"{}
  _A("A",2D)="white"{}
  _B("B",2D)="white"{}
  _Kind("Familia",Float)=0
  _Rough("Rugosidad",Float)=0.5
  _Metal("Metal",Float)=0
  _Tint("Color",Vector)=(1,1,1,1)
  _Paint("Pintura",Vector)=(1,1,1,1)
  _Info("Datos",Vector)=(0,0,0,0)
 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Pass {
 Tags {"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
 #pragma multi_compile_fog
 #include "Luz.hlsl"
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 TEXTURE2D(_A); SAMPLER(sampler_A);
 TEXTURE2D(_B); SAMPLER(sampler_B);
 CBUFFER_START(UnityPerMaterial)
 float4 _Tint; float _Kind, _Rough, _Metal;
 CBUFFER_END
 float _TifonWet;
 UNITY_INSTANCING_BUFFER_START(Cajas)
 UNITY_DEFINE_INSTANCED_PROP(float4,_Paint)
 UNITY_DEFINE_INSTANCED_PROP(float4,_Info)
 UNITY_INSTANCING_BUFFER_END(Cajas)
 struct In {float3 p:POSITION;float3 n:NORMAL;float4 col:COLOR;float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct Out {float4 clip:SV_POSITION;float3 wp:TEXCOORD0;float3 n:TEXCOORD1;float3 local:TEXCOORD2;float3 ln:TEXCOORD3;float2 uv:TEXCOORD4;half3 color:COLOR;float fog:TEXCOORD5;UNITY_VERTEX_INPUT_INSTANCE_ID};
 Out vert(In v){
    Out o;UNITY_SETUP_INSTANCE_ID(v);UNITY_TRANSFER_INSTANCE_ID(v,o);
    o.wp=TransformObjectToWorld(v.p);o.clip=TransformWorldToHClip(o.wp);o.n=TransformObjectToWorldNormal(v.n);
    o.local=v.p*float3(1,1,-1);o.ln=v.n*float3(1,1,-1);o.uv=v.uv;o.color=v.col.rgb;o.fog=ComputeFogFactor(o.clip.z);return o;
 }
 half4 frag(Out i):SV_Target{
    UNITY_SETUP_INSTANCE_ID(i);
    float2 p=i.wp.xz*float2(1,-1);half3 c=_Tint.rgb*i.color;
    float3 n=normalize(i.n);half rough=_Rough, metal=_Metal;
    if (_Kind==1){
      float4 m=UNITY_ACCESS_INSTANCED_PROP(Cajas,_Info);
      c=UNITY_ACCESS_INSTANCED_PROP(Cajas,_Paint).rgb;
      bool side=abs(i.ln.z)>.5;
      float2 uv=float2(side?sign(i.ln.z)*i.local.x:-sign(i.ln.x)*i.local.z,i.ln.y);
      float2 st=uv/float2(16,4)+frac(m.x*float2(7.31,3.77));
      half4 a=SAMPLE_TEXTURE2D(_A,sampler_A,st),b=SAMPLE_TEXTURE2D(_B,sampler_B,st);
      half rust=max(b.r*(.2+.8*smoothstep(.2,2.4,uv.y)),(1-smoothstep(0,.55,uv.y))*a.b);
      rust=max(rust,i.uv.x>.5?a.a*.8:a.g*.22)*lerp(.35,1,m.z);
      c=lerp(c*lerp(.82,1.12,a.r),lerp(half3(.075,.032,.016),half3(.32,.12,.04),b.b),saturate(rust))*(1-.22*b.g);
      if(side&&i.uv.x<.5){
        float2 q=(uv-float2(-4.3,.78))/float2(8.6,1.22);
        float4 rect=float4(0,m.y*120,2048,120);
        if(uv.y>=2.01){
          q=(uv-float2(i.ln.z>0?4.196:-5.646,2.02))/float2(1.45,.42);
          rect=float4(fmod(m.w,8)*256,720+floor(m.w/8)*76,256,76);
        }
        float2 t=(rect.xy+float2(q.x,1-q.y)*rect.zw)/float2(2048,1280);
        half4 ink=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,float2(t.x,1-t.y));
        if(all(q>=0)&&all(q<=1)&&rect.y>=0)c=lerp(c,ink.rgb,ink.a*(1-.4*b.a));
        float rib=sin(uv.x*22.4)*.24*saturate(1-fwidth(uv.x)*6);
        n=normalize(n+TransformObjectToWorldDir(float3(1,0,0))*rib);
      }
      rough=.56+rust*.3;metal=.32;
    }else if(_Kind==2){
      float4 fld=SAMPLE_TEXTURE2D(_A,sampler_A,(p+float2(210,70))/float2(420,150));
      float4 grain=SAMPLE_TEXTURE2D(_B,sampler_B,p*1.7/64);
      float2 joint=abs(frac(p/6+.5)-.5)*6;
      c=lerp(half3(.28,.272,.256),half3(.085,.085,.09),smoothstep(.35,.65,fld.a))*(.7+.5*grain.r);
      c*=lerp(.5,1,smoothstep(0,.035,min(joint.x,joint.y)))*(1-.5*smoothstep(.62,.78,fld.b));
      float lane=abs(frac((p.y+28.0)/27.5)-.79)*27.5;
      if(p.y>-28&&p.y<44&&abs(p.x)<83&&lane<.068&&frac(p.x/5)<.52)c=half3(.78,.62,.24);
      rough=lerp(.8,.13,_TifonWet*saturate(fld.r+.45));
      n=normalize(n+float3(grain.g-.5,0,grain.b-.5)*.085);
    }else if(_Kind==3){
      c=half3(.028,.087,.115);rough=.11;
      n=normalize(n+float3(.07*sin(p.y*2+_Time.y),0,.12*cos(dot(p,float2(.9,.3))+_Time.y)));
    }else if(_Kind==4){return half4(c*1.35,1);}
    else {half4 albedo=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);clip(albedo.a-.42);c*=albedo.rgb;}
    half3 lit=iluminar(i.wp,n,c,rough*(1-_TifonWet*.27),metal);
    return half4(MixFog(lit,i.fog),1);
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }
}
