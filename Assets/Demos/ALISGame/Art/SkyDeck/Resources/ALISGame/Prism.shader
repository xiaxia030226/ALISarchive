Shader "SkyDeck/Prism" {
 SubShader {
  Tags { "Queue"="Transparent+8" "RenderType"="Transparent" }
  Pass {
   Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   struct V { float4 pos:SV_POSITION; float4 tint:COLOR; float4 data:TEXCOORD0; };
   V vert(appdata_full v) {
     V o;
     o.pos=UnityObjectToClipPos(v.vertex);
     o.tint=v.color;
     o.data=v.texcoord;
     return o;
   }
   float lineAt(float dist,float width,float aa) {
     return 1-smoothstep(max(0,width-aa),width+aa,abs(dist));
   }
   float2 rotate2(float2 p,float a) { return float2(p.x*cos(a)-p.y*sin(a),p.x*sin(a)+p.y*cos(a)); }
   float4 frag(V i):SV_Target {
     float2 p=i.data.xy;
     float mode=i.data.z, t=i.data.w;
     float3 tint=i.tint.rgb;
     float3 snow=float3(.94,.998,1);
     float aa=max(.002,length(fwidth(p))*.48);
     float radius=length(p);
     float2 q=abs(p);
     float opacity=1-smoothstep(.56,1,t);
     if(mode<3.5 || mode>8.5) {
       // Range is the outer ink line. The rotating marks live entirely inside it.
       p*=1.08;
       float d=length(p);
       float bearing=atan2(p.y,p.x+1e-6)*.15915494;
       float sector=abs(frac(bearing*8+.5)-.5);
       float ticks=step(.37,frac(bearing*48))*lineAt(d-.929,.023,aa);
       float arc=step(.23,frac(bearing*4-t*.68))*lineAt(d-.884,.009,aa);
       float rim=lineAt(d-.988,.014,aa);
       float halo=saturate(1-abs(d-.963)*10);
       float fill=saturate((1-d)*24);
       float mark=lineAt(d-.806,.018,aa)*step(.32,sector);
       float inside=0, pale=0;
       if(mode<.5) {
          inside=.12*fill*d*d+.44*halo;
          pale=arc+.75*mark;
          opacity=1-smoothstep(.23,1,t);
       }
       else if(mode<1.5) {
          // Hostile countdown: fixed boundary, inward chevrons, shrinking timer.
          float pulse=.5+.5*cos(t*22);
          inside=fill*(.105+.14*t+.065*pulse)+.44*halo;
          mark=lineAt(d+.23*sector-.829,.032,aa)*step(sector,.32);
          pale=lineAt(d-(.15+.734*(1-t)),.012,aa)*.82;
          arc=lineAt(d-.915,.024,aa)*step(t,frac(.5-bearing));
          ticks*=.38;
          opacity=1;
       }
       else if(mode<2.5) {
          float2 cell=abs(rotate2(p,t*1.87));
          float diamond=lineAt(cell.x+cell.y-.81,.009,aa);
          float box=lineAt(max(cell.x,cell.y)-.57,.008,aa);
          inside=fill*.095+.42*halo+.41*lineAt(d-.57,.008,aa);
          pale=diamond+box+lineAt(d-.635,.012,aa);
          mark=lineAt(abs(sector)*.57+abs(d-.79)-.082,.023,aa);
       }
       else if(mode<3.5) {
          float2 c=abs(p);
          float crossMark=step(max(c.x,c.y),.29)*step(min(c.x,c.y),.085);
          float2 a=abs(frac(p*2.5+.5)-.5);
          inside=fill*(.14+.2*step(max(a.x,a.y),.09)*step(min(a.x,a.y),.034))+.43*halo;
          pale=crossMark+arc;
          opacity=.79+.18*sin(t*6.28);
       }
       else {
          inside=fill*(.08+.2*d*d)+halo*.38;
          float2 hex=abs(rotate2(p,1.047*t));
          pale=lineAt(max(hex.y,dot(hex,float2(.866,.5)))-.735,.014,aa);
          mark=lineAt(d+.235*sector-.85,.032,aa)*step(sector,.29);
       }
       float ink=saturate(rim+arc+mark+ticks*.65);
       float alpha=saturate(inside+ink+pale);
       return float4(lerp(tint,snow,saturate(pale+.32*rim)),alpha*opacity*i.tint.a);
     }
     if(mode<4.5 || (mode>6.5 && mode<7.5)) {
       bool focus=mode>6.5;
       float2 a=abs(rotate2(p,focus ? t*1.9 : .16));
       float star=1-smoothstep(.088,.123,sqrt(a.x*a.y)+max(a.x,a.y)*.117);
       float glint=1-smoothstep(.14,.161,radius);
       float aura=pow(saturate(1-radius),3);
       float halo=0;
       if(focus) {
          halo=lineAt(a.x+a.y-.735,.024,aa)+lineAt(radius-.54,.012,aa);
          float2 b=abs(rotate2(p,-t*2.7));
          halo+=lineAt(abs(b.x-.77)+b.y-.092,.024,aa);
          halo+=lineAt(abs(b.y-.77)+b.x-.092,.024,aa);
       }
       return float4(lerp(tint,snow,saturate(star+glint+.47*halo)),saturate(halo+star+aura*2)*(focus ? 1 : opacity));
     }
     if(mode<5.5) {
       float2 a=abs(rotate2(p,.24+t*1.4));
       float d=a.x+a.y;
       float cell=lineAt(d-.53,.143,aa)+.44*lineAt(d,.362,aa);
       return float4(lerp(tint,snow,.56*step(.1,p.y)),saturate(cell)*opacity);
     }
     if(mode<6.5) {
       float d=q.y/max(.02,1-t*t);
       float band=lineAt(d,.33,aa);
       float edge=lineAt(d-.55,.032,aa);
       float shine=lineAt(d,.106,aa);
       float current=lineAt(frac(p.x*4-4*t)-.5,.106,aa)*band;
       return float4(lerp(tint,snow,saturate(shine+.44*current)),saturate(band+edge*.79+.39*saturate(1-d))*opacity);
     }
     // Red projectiles: sharp white centre with a tapered red tail.
     float b=length(float2((p.x-.38)*2.24,p.y));
     float tail=(1-smoothstep(.08,.51,q.y))*saturate((p.x+1)*.95)*step(p.x,.4);
     float outer=1-smoothstep(.67,.94,b);
     return float4(lerp(tint,float3(1,.887,.55),1-smoothstep(.27,.49,b)),saturate(outer+tail));
   }
   ENDCG
  }
 }
}
