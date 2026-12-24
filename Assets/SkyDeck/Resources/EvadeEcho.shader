// 闪避残影用轮廓增强侧面的亮度，整体透明度随残影寿命衰减。
Shader "SkyDeck/EvadeEcho" {
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" }
  Pass {
   ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float _Fade, _Cloak;
   struct v2f { float4 pos:SV_POSITION; float rim:TEXCOORD0; };
   v2f vert(appdata_base v){
     v2f o;
     o.pos=UnityObjectToClipPos(v.vertex);
     o.rim=1-abs(mul((float3x3)UNITY_MATRIX_V,UnityObjectToWorldNormal(v.normal)).z);
     return o;
   }
   float4 frag(v2f i):SV_Target {
     float3 color=lerp(float3(.06,.46+.52*i.rim,1),float3(.55+.35*i.rim,.22,1),_Cloak);
     float edge=smoothstep(.68,.76,i.rim);
     return float4(lerp(color,float3(.78,.96,1),.51*edge),_Fade*(.28+.37*i.rim+.24*edge));
   }
   ENDCG
  }
 }
}
