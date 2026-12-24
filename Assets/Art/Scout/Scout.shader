Shader "SkyDeck/Scout" {
 Properties {
    _MainTex ("Paint", 2D) = "white" {}
    _AcademyPaint ("Illustration atlas", 2D) = "white" {}
    _Illustration ("Illustration strength", Range(0,1)) = .72
    [Toggle(_CAMPUS)] _Campus ("Campus lighting", Float) = 0
    _Edge ("Outline width", Range(0,.003)) = .0016
    _Unlit ("Self light", Range(0,1)) = .32
    _Sheen ("Highlight strength", Range(0,1)) = .1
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
   #pragma shader_feature_local _CAMPUS
   #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
   #include "UnityCG.cginc"
   #include "AutoLight.cginc"
   #include "../../SkyDeck/AcademyLight.cginc"
   struct v2f {
       float4 pos:SV_POSITION;
       float3 normal:TEXCOORD0;
       float3 eye:TEXCOORD1;
       float4 coat:COLOR;
       float4 uv:TEXCOORD2;
       SHADOW_COORDS(3)
       #ifdef _CAMPUS
       float3 world:TEXCOORD4;
       #endif
   };
   sampler2D _MainTex, _AcademyPaint;
   float _Lock, _Flash, _Unlit, _Sheen, _Illustration;
   v2f vert(appdata_full v){
       v2f o;
       o.pos=UnityObjectToClipPos(v.vertex);
       o.normal=UnityObjectToWorldNormal(v.normal);
       o.eye=WorldSpaceViewDir(v.vertex);
       o.coat=v.color;
       o.uv=float4(v.texcoord.xy,v.texcoord1.xy);
       #ifdef _CAMPUS
       o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
       #endif
       TRANSFER_SHADOW(o)
       return o;
   }
   float4 frag(v2f i):SV_Target {
       // RGB is baked occlusion for painted meshes, base colour for untextured kits.
       float3 n=normalize(i.normal), v=normalize(i.eye), l=normalize(_WorldSpaceLightPos0.xyz);
       float gloss=1-step(.78,i.coat.a), light=1-step(.36,i.coat.a);
       float3 base=tex2D(_MainTex,i.uv.xy).rgb*i.coat.rgb;
       // UV1 is zero on plain surfaces and lamps. Preserve the original livery below.
       float3 detail=tex2D(_AcademyPaint,i.uv.zw).rgb;
       base=lerp(base,detail,_Illustration*step(.001,i.uv.z)*(1-light));
       float d=dot(n,l);
       float3 sun=AcademyLight(d,SHADOW_ATTENUATION(i));
       float3 albedo=base*lerp(sun,1,_Unlit);
       #ifdef _CAMPUS
       albedo=CampusLight(albedo,i.world,n);
       albedo*=lerp(float3(.69,.75,.89),1,smoothstep(.02,.55,i.world.y));
       #endif
       float spec=smoothstep(.92,.99,dot(n,normalize(l+v)));
       albedo+=_Sheen*spec*lerp(.16,1,gloss)*saturate(d);
       float3 lamp=lerp(base*1.6,float3(1.6,.19,.04),_Lock);
       float3 result=lerp(albedo,lamp,light);
       return float4(lerp(result,float3(1.7,1.15,.93),_Flash),1);
   }
   ENDCG
  }
  Pass {
   Name "Outline"
   Cull Front
   ZWrite Off
   ZTest Less
   Offset 1, 1
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float _Edge;
   float4 vert(appdata_base v):SV_POSITION {
       float4 p=UnityObjectToClipPos(v.vertex);
       float3 n=mul((float3x3)UNITY_MATRIX_V,UnityObjectToWorldNormal(v.normal));
       p.xy+=n.xy*float2(_ScreenParams.y/_ScreenParams.x,1)*_Edge*p.w;
       return p;
   }
   fixed4 frag():SV_Target {
       clip(_Edge-.00001);
       return float4(.022,.041,.095,1);
   }
   ENDCG
  }
  UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
}
