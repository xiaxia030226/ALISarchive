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
  #include "UnityCG.cginc"
  #include "AutoLight.cginc"
  struct data { float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 normal:TEXCOORD1;float4 col:COLOR;SHADOW_COORDS(2) };
  sampler2D _MainTex;
  float4 _Tint;
  float _Unlit,_Face,_Smile,_Cutout;
  data vert(appdata_full v){
   data o;o.pos=UnityObjectToClipPos(v.vertex);o.normal=UnityObjectToWorldNormal(v.normal);
   o.uv=v.texcoord.xy;o.col=v.color;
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
   float d=dot(n, _WorldSpaceLightPos0.xyz);
   float light=.54*smoothstep(-.08,.08,d)+.46*saturate(d*1.2);
   float3 sun=lerp(float3(.58,.69,.85),float3(1.07,1.045,1.02),light);
   sun*=lerp(float3(.66,.78,.93),1,SHADOW_ATTENUATION(i));
   return float4(albedo*lerp(sun,1,_Unlit),1);
  }
  ENDCG
 }
 UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
}
