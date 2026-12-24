Shader "SkyDeck/Ground contact" {
 SubShader {
  Tags { "Queue"="Transparent-40" "RenderType"="Transparent" }
  Pass {
   ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct V {float4 pos:SV_POSITION; float4 patchUV:TEXCOORD0;};
   V vert(appdata_full v){
       V o;
       o.pos=UnityObjectToClipPos(v.vertex);
       o.patchUV=v.texcoord;
       return o;
   }
   float4 frag(V i):SV_Target {
       float2 p=abs(i.patchUV.xy);
       float radius=lerp(length(p),length(p*p),i.patchUV.z);
       float alpha=(1-smoothstep(.18,1,radius))*i.patchUV.w;
       return float4(.045,.094,.22,alpha);
   }
   ENDCG
  }
 }
}
