// 弹道颜色来自动态网格，边缘衰减再平方，让光带从中心向外柔和淡出。
Shader "SkyDeck/RailLight" {
 SubShader {
  Tags { "Queue"="Transparent+10" "RenderType"="Transparent" }
  Pass {
   Cull Off ZWrite Off
   Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct input { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
   struct output { float4 pos:SV_POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
   output vert(input v) {
     output o;
     o.pos=UnityObjectToClipPos(v.vertex);
     o.uv=v.uv;
     o.color=v.color;
     return o;
   }
   float4 frag(output i):SV_Target {
     if(i.uv.x>1.5) return i.color;
     // Round glints use both axes. Ribbons only feather across their width.
     float falloff=saturate(1-dot(i.uv,i.uv));
     float core=smoothstep(.88,.94,falloff);
     float3 tint=lerp(i.color.rgb,float3(.88,.97,1),.21*core);
     return float4(tint,i.color.a*falloff*falloff);
   }
   ENDCG
  }
 }
}
