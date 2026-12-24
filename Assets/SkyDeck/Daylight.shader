// 先处理轮廓，再绘制主体。自发光权重决定表面保留多少环境光照变化。
Shader "SkyDeck/Daylight" {
 Properties {
  _MainTex ("Albedo",2D)="white" {}
  _Tint ("Tint",Color)=(1,1,1,1)
  _Unlit ("Self light",Range(0,1))=0
  _Edge ("Edge",Float)=0
  _Smile ("Smile",Float)=0
  _Face ("Face",Float)=0
  _Cutout ("Mouth alpha cutoff",Float)=0
  [Toggle(_DECK_TILES)] _DeckTiles ("Porcelain floor", Float)=0
  _AcademyPaint ("Campus illustration atlas",2D)="white" {}
 }
 SubShader{
 Tags { "RenderType"="Opaque" }
 Pass {
  Cull Front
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
  fixed4 frag():SV_Target {clip(_Edge-.00001);return float4(.022,.041,.095,1);}
  ENDCG
 }
 Pass {
  Tags {"LightMode"="ForwardBase"}
  Cull Off
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
  #pragma shader_feature_local _DECK_TILES
  #include "UnityCG.cginc"
  #include "AutoLight.cginc"
  #include "AcademyLight.cginc"
  struct data {
   float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 normal:TEXCOORD1;float4 col:COLOR;SHADOW_COORDS(2)
   #ifdef _DECK_TILES
   float3 local:TEXCOORD3;
   float3 mural:TEXCOORD4;
   #endif
  };
  sampler2D _MainTex;
  sampler2D _AcademyPaint;
  float4 _Tint;
  float _Unlit,_Face,_Smile,_Cutout;
  data vert(appdata_full v){
   data o;o.pos=UnityObjectToClipPos(v.vertex);o.normal=UnityObjectToWorldNormal(v.normal);
   o.uv=v.texcoord.xy;o.col=v.color;
   #ifdef _DECK_TILES
   o.local=v.vertex.xyz;
   o.mural=v.texcoord1.xyz;
   #endif
   TRANSFER_SHADOW(o)
   return o;
  }
  fixed4 frag(data i):SV_Target{
   float4 texel=tex2D(_MainTex,i.uv);
   clip(texel.a-_Cutout);
   float3 albedo=texel.rgb*_Tint.rgb*lerp(i.col.rgb,1.0,_Face);
   if (_Smile>.5 && i.uv.y<.17 && i.uv.x<.25) {
    float2 m=i.uv-float2(.125,.107);
    float smile=length(float2(max(abs(m.x)-.023,0),m.y-10*m.x*m.x));
    albedo=lerp(float3(.18,.055,.09),float3(.97,.81,.76),smoothstep(.003,.007,smile));
   }
   float3 n=normalize(i.normal);
   #ifdef _DECK_TILES
   float3 paint=tex2D(_AcademyPaint,i.mural.xy).rgb;
   albedo=lerp(albedo,paint,i.mural.z);
   // Only the two-metre floor slabs. Preserve markings and the narrow annex.
   if(abs(i.local.y)<.003 && i.local.z<6 && n.y>.99){
    float2 tile=frac(i.local.xz*.5);
    float2 border=min(tile,1-tile);
    float seam=1-smoothstep(.005,.044,min(border.x,border.y));
    float lip=1-smoothstep(.008,.02,min(tile.x,tile.y));
    albedo*=lerp(1,float3(.83,.88,.96),seam);
    albedo+=.066*lip;
    albedo*=.965+.035*tile.y;
   }
   #endif
   float d=dot(n, _WorldSpaceLightPos0.xyz);
   float3 sun=AcademyLight(d,SHADOW_ATTENUATION(i));
   float3 rgb=albedo*lerp(sun,1,_Unlit);
   #ifdef _DECK_TILES
   rgb=CampusLight(rgb,mul(unity_ObjectToWorld,float4(i.local,1)).xyz,n);
   #endif
   return float4(rgb,1);
  }
  ENDCG
 }
 UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
}
