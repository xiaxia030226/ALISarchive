// 侦察机的表面着色。命中闪光由外部传入，最后与正常光照结果混合。
Shader "SkyDeck/Scout" {
 Properties {
    _Lock ("Target lock",Range(0,1))=0
    _Flash ("Damage",Range(0,1))=0
 }
 SubShader {
  Tags {"RenderType"="Opaque"}
  Pass {
   Tags {"LightMode"="ForwardBase"}
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
   #include "UnityCG.cginc"
   #include "AutoLight.cginc"
   struct v2f {
       float4 pos:SV_POSITION;
       float3 normal:TEXCOORD0;
       float3 eye:TEXCOORD1;
       float4 coat:COLOR;
       SHADOW_COORDS(2)
   };
   float _Lock, _Flash;
   v2f vert(appdata_full v){
       v2f o;
       o.pos=UnityObjectToClipPos(v.vertex);
       o.normal=UnityObjectToWorldNormal(v.normal);
       o.eye=WorldSpaceViewDir(v.vertex);
       o.coat=v.color;
       TRANSFER_SHADOW(o)
       return o;
   }
   float4 frag(v2f i):SV_Target {
       // Coating alpha encodes lights, polished parts, and painted armour.
       float3 n=normalize(i.normal), v=normalize(i.eye), l=normalize(_WorldSpaceLightPos0.xyz);
       float gloss=1-step(.78,i.coat.a), light=1-step(.36,i.coat.a);
       float3 base=i.coat.rgb;
       float day=smoothstep(-.12,.08,dot(n,l))*.55+.45*saturate(dot(n,l));
       float3 albedo=base*lerp(float3(.48,.58,.78),float3(1.12,1.08,1.05),day);
       float rim=pow(1-saturate(dot(n,v)),3);
       float spec=pow(saturate(dot(n,normalize(l+v))),lerp(32,64,gloss));
       albedo+=lerp(.13,.42,gloss)*spec + rim*float3(.09,.14,.23);
       albedo*=lerp(float3(.62,.72,.9),1,SHADOW_ATTENUATION(i));
       float3 lamp=lerp(base*1.6,float3(1.6,.19,.04),_Lock);
       float3 result=lerp(albedo,lamp,light);
       return float4(lerp(result,float3(1.7,1.15,.93),_Flash),1);
   }
   ENDCG
  }
  UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
}
