Shader "Sun/Lettering" {
 Properties { _MainTex("Font", 2D)="white"{} }
 SubShader {
 Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
 Cull Back ZTest LEqual ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct attr { float4 vertex : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct vary { float4 clip : SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; UNITY_VERTEX_OUTPUT_STEREO };
 sampler2D _MainTex;
 vary vert(attr v){ vary o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.clip=TransformObjectToHClip(v.vertex.xyz);o.color=v.color;o.uv=v.uv;return o;}
 half4 frag(vary i) : SV_Target {return half4(i.color.rgb,i.color.a*tex2D(_MainTex,i.uv).a);}
 ENDHLSL
 }
 }
}
