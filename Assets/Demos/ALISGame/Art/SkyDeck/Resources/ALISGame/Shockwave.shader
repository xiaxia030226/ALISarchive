// 冲击波偏移屏幕采样坐标并给波纹着色，只扭曲画面，不改变场景坐标。
Shader "SkyDeck/Shockwave" {
 SubShader {
  Tags { "Queue"="Transparent+5" "RenderType"="Transparent" }
  GrabPass { "_SkyDeckFrame" }
  Pass {
   Cull Off ZWrite Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _SkyDeckFrame;
   float _Phase;
   struct v2f { float4 pos:SV_POSITION; float4 grab:TEXCOORD0; float2 local:TEXCOORD1; };
   v2f vert(appdata_base v){
     v2f o;
     o.pos=UnityObjectToClipPos(v.vertex);
     o.grab=ComputeGrabScreenPos(o.pos);
     o.local=v.vertex.xy;
     return o;
   }
   float4 frag(v2f i):SV_Target{
     float d=length(i.local)-(.16+.7*_Phase);
     clip(.125-abs(d));
     float ripple=(1-_Phase)*sin(d*25)*(1-abs(d)*8);
     float2 uv=i.grab.xy/i.grab.w+i.local*float2(1,_ProjectionParams.x)*ripple*.036;
     float ring=(1-_Phase)*(1-smoothstep(.004,.016,abs(d)));
     return tex2D(_SkyDeckFrame,uv)+float4(.04,.13,.17,0)*abs(ripple)+float4(.22,.57,.74,0)*ring;
   }
   ENDCG
  }
 }
}
