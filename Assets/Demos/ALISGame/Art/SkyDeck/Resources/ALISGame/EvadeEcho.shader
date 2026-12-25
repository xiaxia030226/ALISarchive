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
   struct v2f { float4 pos:SV_POSITION; float rim:TEXCOORD0; float3 world:TEXCOORD1; };
   v2f vert(appdata_base v){
     v2f o;
     o.pos=UnityObjectToClipPos(v.vertex);
     o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
     o.rim=1-abs(mul((float3x3)UNITY_MATRIX_V,UnityObjectToWorldNormal(v.normal)).z);
     return o;
   }
   float4 frag(v2f i):SV_Target {
     float3 color=lerp(float3(.06,.46+.52*i.rim,1),float3(.55+.35*i.rim,.22,1),_Cloak);
     float edge=smoothstep(.68,.76,i.rim);
     float scan=1-smoothstep(.04,.105,abs(frac(i.world.y*9+_Fade*1.7)-.5));
     float fracture=step(.72,frac((i.world.x+i.world.z)*4+floor(i.world.y*9)*.61));
     float highlight=(1-_Cloak)*scan;
     return float4(lerp(color,float3(.78,.96,1),saturate(.82*edge+.47*highlight)),
        _Fade*(.22+.27*i.rim+.37*edge+.27*highlight)*(1-.42*fracture*(1-_Cloak)));
   }
   ENDCG
  }
 }
}
