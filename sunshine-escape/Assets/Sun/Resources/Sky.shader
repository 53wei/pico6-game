Shader "Sun/MorningSky"{
SubShader{
Tags{"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
Cull Off ZWrite Off
Pass{
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct Out{float4 pos:SV_POSITION;float3 local:TEXCOORD0;};
Out vert(float4 v:POSITION){Out o;o.pos=TransformObjectToHClip(v.xyz);o.local=v.xyz;return o;}
half4 frag(Out o):SV_Target{
float3 n=normalize(o.local);
float d=max(0,dot(n,normalize(float3(-.83,.49,-.40))));
float3 c=lerp(float3(1,.915,.760),float3(.40,.754,.956),saturate(n.y*2.45+.09));
c=lerp(c,float3(.2,.52,.88),saturate(n.y-.3));
c=lerp(c,float3(1,.9,.53),pow(d,17)*.55);
return half4(lerp(c,1.0,smoothstep(.994,.9946,d)),1);
}
ENDHLSL
}
}
}
