Shader "ALISGame/SingleMap/Canopy" {
Properties {_Fade("Visibility",Range(0,1))=1}
SubShader {
 Tags {"Queue"="AlphaTest" "RenderType"="TransparentCutout"}
 Pass {
 Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float _Fade;
 struct Out {float4 pos:SV_POSITION;float4 c:COLOR;};
 Out vert(appdata_full v){
 Out o;o.pos=UnityObjectToClipPos(v.vertex);
 float n=dot(UnityObjectToWorldNormal(v.normal),normalize(float3(-.38,1,-.25)));
 o.c=float4(v.color.rgb*lerp(float3(.52,.63,.84),float3(1,1,1),saturate(n+.12)),1);
 return o;}
 float4 frag(Out i):SV_Target{
 float d=frac(52.982*frac(dot(floor(i.pos.xy),float2(.06711,.00584))));
 clip(_Fade-d-.00001);return i.c;}
 ENDCG
 }
}
}
