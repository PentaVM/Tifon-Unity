#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
half3 iluminar(float3 pos,half3 n,half3 baseColor, half rough,half metal)
{
    half3 view=GetWorldSpaceNormalizeViewDir(pos);
    Light sun=GetMainLight(TransformWorldToShadowCoord(pos));
    half3 c=baseColor*max(SampleSH(n),half3(.038,.044,.06));
    uint count=GetAdditionalLightsCount();
    for(uint j=0;j<=count;j++){
        Light l=sun;
        if(j>0) l=GetAdditionalLight(j-1,pos);
        half3 h=SafeNormalize(l.direction+view);
        half spec=pow(saturate(dot(n,h)),lerp(144.0h,5.0h,rough))*lerp(1.1h,.08h,rough);
        half3 f=lerp(half3(.23,.23,.23),baseColor,metal);
        c+=(baseColor*(1-metal*.54h)+f*spec)*l.color*(l.distanceAttenuation*l.shadowAttenuation*saturate(dot(n,l.direction)));
    }
    half fres=pow(1-saturate(dot(n,view)),4);
    return c+GlossyEnvironmentReflection(reflect(-view,n),rough,1)*(1-rough)*(.055h+.5h*fres+.12h*metal);
}
